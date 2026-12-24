using SpaceBattle.Lib;
using System.Text.Json;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class MigrationQuarantineTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HandoffPublishesOnlyAfterReplayResumesAtFailedHead(bool backpressure)
    {
        var clock = new ManualClock();
        var delivered = new List<long>();
        var state = new GameGenerationState();
        var source = new AgentTurnCoordinator(state, new RecordingRouter(_ => throw new InvalidOperationException()));
        var failure = backpressure ? MessageHandlingResult.RejectedBufferFull : MessageHandlingResult.RejectedQuarantineClosed;
        var destination = new ReplayDestination(delivered) { Failure = failure };
        var handoff = new MigrationHandoffCoordinator(source, destination, 3, TimeSpan.FromTicks(10), clock);
        Assert.Throws<ArgumentNullException>(() => new MigrationHandoffCoordinator(source, null!, 3, TimeSpan.FromTicks(10), clock));
        Assert.True(handoff.Accept(Packet(1)));
        Assert.True(handoff.Accept(Packet(2)));
        clock.Ticks = 19;
        Assert.True(handoff.Accept(Packet(3)));
        Assert.Throws<InvalidOperationException>(() => handoff.CompleteMigration());
        Assert.Empty(delivered);
        clock.Ticks = 20;
        destination.Throw = !backpressure;
        Assert.Throws<InvalidOperationException>(() => handoff.CompleteMigration());
        Assert.Equal(new long[] { 1 }, delivered);
        Assert.Equal(MessageHandlingResult.RejectedQuarantineClosed, handoff.Handle(Packet(4)));
        destination.Throw = false;
        Assert.Throws<InvalidOperationException>(() => handoff.CompleteMigration());
        Assert.Equal(new long[] { 1 }, delivered);
        destination.Failure = MessageHandlingResult.Accepted;
        Assert.Equal(2, handoff.CompleteMigration());
        Assert.True(handoff.Accept(Packet(4)));
        Assert.Equal(new long[] { 1, 2, 3, 4 }, delivered);
        Assert.Throws<InvalidOperationException>(() => handoff.CompleteMigration());
    }

    [Fact]
    public void NestedCompletionCannotReplayHeadTwice()
    {
        var delivered = new List<string>();
        Exception? nested = null;
        AgentMigrationBuffer buffer = null!;
        IAgentTurnCoordinator receiver = null!;
        receiver = new Recipient(message =>
        {
            delivered.Add(message.AgentId);
            if (delivered.Count == 1)
                nested = Record.Exception(() => buffer.CompleteMigration(receiver));
            return true;
        });
        buffer = Prepare(receiver);
        var count = 0;
        var outer = Record.Exception(() => count = buffer.CompleteMigration(receiver));
        Assert.True(outer is null, $"{string.Join(", ", delivered)}: {outer?.Message}");
        Assert.IsType<InvalidOperationException>(nested);
        Assert.Equal(2, count);
        Assert.Equal(["A", "B"], delivered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RetryBeginsAtUnacceptedMessage(bool throws)
    {
        var delivered = new List<string>();
        var attempts = new List<string>();
        var reject = true;
        var receiver = new Recipient(message =>
        {
            attempts.Add(message.AgentId);
            if (reject && message.AgentId == "B")
            {
                if (throws) throw new InvalidOperationException("Unavailable");
                return false;
            }
            delivered.Add(message.AgentId);
            return true;
        });
        var buffer = Prepare(receiver);
        Assert.Throws<InvalidOperationException>(() => buffer.CompleteMigration(receiver));
        Assert.Equal(["A"], delivered);
        Assert.False(buffer.Accept(Packet(3)));
        reject = false;
        Assert.Equal(1, buffer.CompleteMigration(receiver));
        Assert.Equal(["A", "B"], delivered);
        Assert.Equal(["A", "B", "B"], attempts);
    }

    private static AgentMigrationBuffer Prepare(IAgentTurnCoordinator receiver)
    {
        var buffer = new AgentMigrationBuffer(receiver, 2);
        buffer.BeginMigration();
        Assert.True(buffer.Accept(Packet(1) with { AgentId = "A" }));
        Assert.True(buffer.Accept(Packet(2) with { AgentId = "B" }));
        return buffer;
    }

    private sealed class Recipient(Func<AgentActionMessage, bool> accept) : IAgentTurnCoordinator
    {
        public bool Accept(AgentActionMessage message) => accept(message);
    }

    private sealed class RecordingRouter(Action<AgentActionMessage> route) : IAgentActionRouter
    {
        public void Route(AgentActionMessage message) => route(message);
    }

    private sealed class ReplayDestination(List<long> delivered) : IDiagnosticAgentTurnCoordinator
    {
        public MessageHandlingResult Failure { get; set; }
        public bool Throw { get; set; }
        public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;
        public MessageHandlingResult Handle(AgentActionMessage message)
        {
            if (message.Generation == 2 && Throw) throw new InvalidOperationException("Destination unavailable.");
            if (message.Generation == 2 && Failure != MessageHandlingResult.Accepted) return Failure;
            delivered.Add(message.Generation);
            return MessageHandlingResult.Accepted;
        }
    }
    [Fact]
    public void OldRouteClosesExactlyAtTwiceTtlAndReplaysOnlyCurrentPackets()
    {
        var clock = new ManualClock();
        var state = new GameGenerationState();
        state.Advance("game", 2);
        var queue = new Receiver();
        var destination = new AgentTurnCoordinator(state, new TrustedAgentActionRouter("game", "b", state, queue,
            new Dictionary<string, Func<AgentActionMessage, ICommand>> { ["Step"] = _ => new EmptyCommand() }));
        var buffer = new AgentMigrationBuffer(destination, 3);
        var ttl = TimeSpan.FromTicks(10);
        buffer.BeginMigration(ttl, clock);
        Assert.True(buffer.Accept(Packet(1)));
        clock.Ticks = 19;
        Assert.True(buffer.Accept(Packet(2)));
        Assert.Throws<InvalidOperationException>(() => buffer.CompleteMigration(destination));
        clock.Ticks = 20;
        Assert.False(buffer.Accept(Packet(2)));
        Assert.Equal(1, buffer.CompleteMigration(destination));
        Assert.Single(queue.Commands);
        Assert.False(buffer.Accept(Packet(2)));
        Assert.Throws<InvalidOperationException>(buffer.BeginMigration);
    }

    [Fact]
    public void ScriptedAgentsReachExpectedStateAcrossGenerations()
    {
        var state = new GameGenerationState();
        var queue = new Receiver();
        int position = 0;
        var idle = new AgentProxy(null);
        var moving = new AgentProxy(new AgentTurnCoordinator(state, new TrustedAgentActionRouter("game", "b", state, queue,
            new Dictionary<string, Func<AgentActionMessage, ICommand>> { ["Step"] = _ => new ActionCommand(() => position++) })));
        for (long generation = 1; generation <= 3; generation++)
        {
            state.Advance("game", generation);
            Assert.False(idle.Play(generation));
            Assert.True(moving.Play(generation));
            Assert.False(moving.Play(generation));
            queue.Commands.Dequeue().Execute();
        }
        Assert.Equal(3, position);
        Assert.Empty(queue.Commands);
    }

    private static AgentActionMessage Packet(long generation) => new("game", "b", generation, "Step", new Dictionary<string, JsonElement>());
    private sealed class AgentProxy(IAgentTurnCoordinator? route)
    {
        public bool Play(long generation) => route?.Accept(Packet(generation)) ?? false;
    }
    private sealed class ManualClock : TimeProvider
    {
        public long Ticks { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Ticks;
    }
    private sealed class Receiver : ICommandReceiver
    {
        public Queue<ICommand> Commands { get; } = new();
        public void Receive(ICommand command) => Commands.Enqueue(command);
    }
}