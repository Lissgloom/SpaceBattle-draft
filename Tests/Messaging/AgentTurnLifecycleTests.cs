using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class AgentTurnLifecycleTests
{
    [Fact]
    public async Task OnlyRoutedRepliesCompleteBarrierDuringReplay()
    {
        var barrier = new AgentResponseBarrier("game", 2, ["a", "b"], TimeSpan.FromSeconds(10), TimeProvider.System, new Scope(), new EmptyCommand());
        var state = new GameGenerationState();
        state.Advance("game", 2);
        var destination = new BarrierTurnCoordinator(new AgentTurnCoordinator(state, new RecordingRouter([])), barrier);
        var buffer = new AgentMigrationBuffer(destination, 4);
        buffer.BeginMigration();
        Assert.True(buffer.Accept(Message(2, "a")));
        Assert.True(buffer.Accept(Message(2, "a")));
        Assert.True(buffer.Accept(Message(1, "b")));
        Assert.True(buffer.Accept(Message(2, "b")));
        Assert.False(barrier.Completion.IsCompleted);
        Assert.Equal(2, buffer.CompleteMigration(destination));
        Assert.True(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task AllExpectedAgentsWakeOnceDespiteDuplicateAndStaleReplies()
    {
        var wakes = 0;
        var barrier = new AgentResponseBarrier("game", 3, ["a", "b", "a"], TimeSpan.FromSeconds(10), TimeProvider.System, new Scope(),
            new ActionCommand(() => Interlocked.Increment(ref wakes)));
        Assert.False(barrier.Record(2, "a"));
        Assert.False(barrier.Record(3, "unknown"));
        Assert.True(barrier.Record(3, "b"));
        Assert.False(barrier.Record(3, "b"));
        Assert.False(barrier.Completion.IsCompleted);
        Assert.True(barrier.Record(3, "a"));
        Assert.True(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(barrier.Record(3, "a"));
        Assert.Equal(1, wakes);
    }

    [Fact]
    public async Task TimeoutWakesOnceAndRejectsLateReply()
    {
        int wakes = 0;
        var barrier = new AgentResponseBarrier("game", 3, ["a"], TimeSpan.Zero, TimeProvider.System, new Scope(),
            new ActionCommand(() => wakes++));
        Assert.False(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(barrier.Record(3, "a"));
        Assert.Equal(1, wakes);
    }

    [Fact]
    public async Task NoExpectedAgentsWakeWithoutWaitingAndSignalFailuresAreObservable()
    {
        var empty = new AgentResponseBarrier("game", 0, [], TimeSpan.FromSeconds(10), TimeProvider.System, new Scope(), new EmptyCommand());
        Assert.True(await empty.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        var broken = new AgentResponseBarrier("game", 0, [], TimeSpan.Zero, TimeProvider.System, new Scope(),
            new ActionCommand(() => throw new InvalidOperationException()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => broken.Completion);
    }

    [Fact]
    public void MigrationReplaysSnapshotInOrderAndDestinationRejectsOldGenerations()
    {
        var source = new RecordingCoordinator(_ => true);
        var targetGenerations = new GameGenerationState();
        targetGenerations.Advance("game", 2);
        var routed = new List<AgentActionMessage>();
        var destination = new AgentTurnCoordinator(targetGenerations, new RecordingRouter(routed));
        var buffer = new AgentMigrationBuffer(source, 3);
        Assert.True(buffer.Accept(Message(1, "a")));
        buffer.BeginMigration();
        Assert.Throws<InvalidOperationException>(buffer.BeginMigration);
        Assert.True(buffer.Accept(Message(1, "a")));
        using (var json = JsonDocument.Parse("5"))
        {
            var arguments = new Dictionary<string, JsonElement> { ["amount"] = json.RootElement };
            Assert.True(buffer.Accept(Message(2, "b") with { Arguments = arguments }));
            arguments.Clear();
        }
        Assert.True(buffer.Accept(Message(2, "c")));
        Assert.False(buffer.Accept(Message(2, "d")));
        Assert.Equal(2, buffer.CompleteMigration(destination));
        Assert.Equal(5, routed[0].Arguments["amount"].GetInt32());
        Assert.Equal(new[] { "b", "c" }, routed.Select(message => message.AgentId));
        Assert.True(buffer.Accept(Message(2, "d")));
        Assert.Single(source.Messages);
        Assert.Throws<InvalidOperationException>(() => buffer.CompleteMigration(destination));
    }

    [Fact]
    public void ReplayRetryKeepsFailedAndLaterEntriesWithoutRepeatingAcceptedPrefix()
    {
        var buffer = new AgentMigrationBuffer(new RecordingCoordinator(_ => true), 3);
        buffer.BeginMigration();
        foreach (var agent in new[] { "a", "b", "c" }) Assert.True(buffer.Accept(Message(2, agent)));
        bool fail = true;
        var destination = new RecordingCoordinator(message =>
        {
            if (fail && message.AgentId == "b") throw new InvalidOperationException();
            return true;
        });
        Assert.Throws<InvalidOperationException>(() => buffer.CompleteMigration(destination));
        Assert.Equal("a", Assert.Single(destination.Messages).AgentId);
        fail = false;
        Assert.Equal(2, buffer.CompleteMigration(destination));
        Assert.Equal(new[] { "a", "b", "c" }, destination.Messages.Select(message => message.AgentId));
    }

    private static AgentActionMessage Message(long generation, string agent) =>
        new("game", agent, generation, "Move", new Dictionary<string, JsonElement>());

    private sealed class RecordingCoordinator(Func<AgentActionMessage, bool> accept) : IAgentTurnCoordinator
    {
        public List<AgentActionMessage> Messages { get; } = new();
        public bool Accept(AgentActionMessage message)
        {
            if (!accept(message)) return false;
            Messages.Add(message);
            return true;
        }
    }

    private sealed class RecordingRouter(List<AgentActionMessage> messages) : IAgentActionRouter
    {
        public void Route(AgentActionMessage message) => messages.Add(message);
    }
}