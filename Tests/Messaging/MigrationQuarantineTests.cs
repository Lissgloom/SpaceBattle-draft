using SpaceBattle.Lib;
using System.Text.Json;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class MigrationQuarantineTests
{
    [Fact]
    public void ReentrantClockCannotEnqueueAfterQuarantineCloses()
    {
        var clock = new ManualClock();
        var delivered = new List<long>();
        var receiver = new Recipient(message => { delivered.Add(message.Generation); return true; });
        var buffer = new AgentMigrationBuffer(receiver, 1);
        buffer.BeginMigration(TimeSpan.FromTicks(10), clock);
        clock.Ticks = 19;
        clock.OnNextRead = () =>
        {
            clock.Ticks = 20;
            Assert.Equal(0, buffer.CompleteMigration(receiver));
        };

        Assert.Equal(MessageHandlingResult.RejectedQuarantineClosed, buffer.Handle(Packet(1)));
        Assert.Equal(20, clock.Ticks);
        Assert.Empty(delivered);
        Assert.Throws<InvalidOperationException>(() => buffer.CompleteMigration(receiver));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NetworkFailureRetainsHeadForOneOrderedRetry(bool webSocket)
    {
        Exception failure = webSocket ? new System.Net.WebSockets.WebSocketException() : new System.Net.Sockets.SocketException();
        var attempts = new List<string>();
        var delivered = new List<string>();
        var receiver = new Recipient(message =>
        {
            attempts.Add(message.AgentId);
            if (attempts.Count == 1) throw failure;
            delivered.Add(message.AgentId);
            return true;
        });
        var buffer = Prepare(receiver);

        Assert.False(buffer.CompleteMigration(receiver, out var accepted));
        Assert.Equal(0, accepted);
        Assert.Empty(delivered);
        Assert.True(buffer.CompleteMigration(receiver, out accepted));
        Assert.Equal(2, accepted);
        Assert.Equal(["A", "A", "B"], attempts);
        Assert.Equal(["A", "B"], delivered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReentrantSnapshotUsesCurrentRouteAndCapacity(bool complete)
    {
        var delivered = new List<long>();
        var receiver = new Recipient(message => { delivered.Add(message.Generation); return true; });
        var buffer = new AgentMigrationBuffer(receiver, 1);
        buffer.BeginMigration();
        var arguments = new Moq.Mock<IReadOnlyDictionary<string, JsonElement>>();
        arguments.Setup(x => x.Count).Returns(1);
        arguments.Setup(x => x.GetEnumerator()).Returns(() =>
        {
            if (complete) Assert.Equal(0, buffer.CompleteMigration(receiver));
            else Assert.True(buffer.Accept(Packet(2)));
            return Packet(1).Arguments.GetEnumerator();
        });
        var result = buffer.Handle(Packet(1) with { Arguments = arguments.Object });
        Assert.Equal(complete ? MessageHandlingResult.Accepted : MessageHandlingResult.RejectedBufferFull, result);
        if (!complete) Assert.Equal(1, buffer.CompleteMigration(receiver));
        Assert.Equal(complete ? 1 : 2, Assert.Single(delivered));
    }

    [Theory]
    [InlineData("b", "Forbidden")]
    [InlineData("foreign", "Step")]
    [InlineData("b", " ")]
    public void InvalidHeadCannotBlockTrustedHandoff(string agent, string key)
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var queue = new Receiver();
        var destination = new AgentTurnCoordinator(state, new TrustedAgentActionRouter("game", "b", state, queue,
            new Dictionary<string, Func<AgentActionMessage, ICommand>> { ["Step"] = _ => new EmptyCommand() }));
        var clock = new ManualClock();
        var handoff = new MigrationHandoffCoordinator(new Recipient(_ => false), destination, 3, TimeSpan.FromTicks(5), clock);
        Assert.True(handoff.Accept(Packet(1) with { AgentId = agent, CommandKey = key }));
        Assert.True(handoff.Accept(Packet(1)));
        Assert.True(handoff.Accept(Packet(1)));
        clock.Ticks = 10;
        Assert.Equal(1, handoff.CompleteMigration());
        Assert.Single(queue.Commands);
        state.Advance("game", 2);
        Assert.True(handoff.Accept(Packet(2)));
        Assert.Equal(2, queue.Commands.Count);
    }

    [Fact]
    public async Task BarrierKeepsTemporarilyRejectedHead()
    {
        var ready = false;
        var deliveries = 0;
        var barrier = new AgentResponseBarrier("game", 1, ["b"], TimeSpan.FromSeconds(10),
            TimeProvider.System, new Scope(), new EmptyCommand());
        var destination = new BarrierTurnCoordinator(new Recipient(_ =>
        {
            if (!ready) return false;
            deliveries++;
            return true;
        }), barrier);
        var buffer = new AgentMigrationBuffer(destination, 2);
        buffer.BeginMigration();
        Assert.True(buffer.Accept(Packet(1) with { GameId = "other" }));
        Assert.True(buffer.Accept(Packet(1)));
        Assert.Throws<InvalidOperationException>(() => buffer.CompleteMigration(destination));
        Assert.False(buffer.CompleteMigration(destination, out var count));
        Assert.Equal(0, count);
        Assert.False(barrier.Completion.IsCompleted);
        ready = true;
        Assert.Equal(1, buffer.CompleteMigration(destination));
        Assert.Equal(1, deliveries);
        Assert.True(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void HandoffRetainsHeadOnTransportFailure()
    {
        var clock = new ManualClock();
        var delivered = new List<long>();
        var faults = new Queue<Exception>([new IOException(), new TimeoutException(),
            new System.Net.Http.HttpRequestException(), new InvalidOperationException(), new FormatException()]);
        var target = new Recipient(message =>
        {
            if (message.Generation == 2 && faults.TryDequeue(out var failure)) throw failure;
            delivered.Add(message.Generation);
            return true;
        });
        var handoff = new MigrationHandoffCoordinator(target, target, 3, TimeSpan.FromTicks(5), clock);
        foreach (var generation in new long[] { 1, 2, 3 }) Assert.True(handoff.Accept(Packet(generation)));
        clock.Ticks = 10;
        Assert.False(handoff.CompleteMigration(out var count));
        Assert.Equal(1, count);
        while (faults.Count > 1)
        {
            Assert.False(handoff.CompleteMigration(out count));
            Assert.Equal(0, count);
        }
        Assert.Throws<FormatException>(() => handoff.CompleteMigration(out _));
        Assert.Equal([1L], delivered);
        Assert.True(handoff.CompleteMigration(out count));
        Assert.Equal(2, count);
        Assert.Equal([1L, 2L, 3L], delivered);
    }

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
        public Action? OnNextRead { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp()
        {
            var timestamp = Ticks;
            var callback = OnNextRead;
            OnNextRead = null;
            callback?.Invoke();
            return timestamp;
        }
    }
    private sealed class Receiver : ICommandReceiver
    {
        public Queue<ICommand> Commands { get; } = new();
        public void Receive(ICommand command) => Commands.Enqueue(command);
    }
}
