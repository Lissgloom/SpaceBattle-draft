using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class ProxyBarrierScenarioTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeadlineWakesWhileDeliveryIsStillBlocked(bool fail)
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var watchdog = TimeSpan.FromSeconds(5);
        var clock = new TurnClock();
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var wakes = 0;
        var effects = 0;
        var barrier = new AgentResponseBarrier("game", 1, ["AgentA"], TimeSpan.FromSeconds(1), clock, new Scope(),
            new ActionCommand(() => Interlocked.Increment(ref wakes)));
        var target = new Moq.Mock<IAgentTurnCoordinator>();
        var error = new InvalidOperationException();
        target.Setup(x => x.Accept(Moq.It.IsAny<AgentActionMessage>())).Returns(() =>
        {
            entered.Set();
            Assert.True(release.Wait(watchdog));
            if (fail) throw error;
            return state.RunIfCurrent("game", 1, () => { effects++; return true; });
        });
        var proxy = new TurnProxy("game", "AgentA", new BarrierTurnCoordinator(target.Object, barrier));
        var handler = Task.Run(() => proxy.Play(1));
        try
        {
            Assert.True(entered.Wait(watchdog));
            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.False(await barrier.Completion.WaitAsync(watchdog));
            Assert.Equal(1, Volatile.Read(ref wakes));
            Assert.False(handler.IsCompleted);
            Assert.False(proxy.Play(1));
            state.Advance("game", 2);
        }
        finally { release.Set(); }
        if (fail) Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(() => handler.WaitAsync(watchdog)));
        else Assert.False(await handler.WaitAsync(watchdog));
        Assert.Equal(0, effects);
        Assert.Equal(1, wakes);
    }

    [Fact]
    public async Task ForeignGameCannotReserveTheSameAgent()
    {
        var wakes = 0;
        var barrier = new AgentResponseBarrier("alpha", 1, ["AgentA"], TimeSpan.FromSeconds(5), TimeProvider.System,
            new Scope(), new ActionCommand(() => wakes++));
        var target = new Moq.Mock<IAgentTurnCoordinator>();
        target.Setup(x => x.Accept(Moq.It.IsAny<AgentActionMessage>())).Returns(true);
        var coordinator = new BarrierTurnCoordinator(target.Object, barrier);
        Assert.False(new TurnProxy("beta", "AgentA", coordinator).Play(1));
        target.VerifyNoOtherCalls();
        Assert.False(barrier.Completion.IsCompleted);
        Assert.Equal(0, wakes);
        Assert.True(new TurnProxy("alpha", "AgentA", coordinator).Play(1));
        Assert.True(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, wakes);
    }

    [Fact]
    public async Task SilentExpectedProxyTimesOutOnceAndItsLateReplyCannotPolluteNextTurn()
    {
        const string game = "game";
        const long generation = 7;
        var generations = new GameGenerationState();
        generations.Advance(game, generation);
        var clock = new TurnClock();
        var queue = new TurnQueue();
        var timeout = TimeSpan.FromMilliseconds(50);
        var watchdog = TimeSpan.FromSeconds(5);
        int position = 0, wakes = 0;
        AgentTurnCoordinator Route(string agent, int amount) => new(generations,
            new TrustedAgentActionRouter(game, agent, generations, queue,
                new Dictionary<string, Func<AgentActionMessage, ICommand>>
                {
                    ["Step"] = _ => new ActionCommand(() => position = checked(position + amount))
                }));
        var agentA = Route("AgentA", 1);
        var agentB = Route("AgentB", 10);
        AgentResponseBarrier Start(long turn) => new(game, turn, ["AgentA", "AgentB"], timeout, clock, new Scope(),
            new ActionCommand(() => Interlocked.Increment(ref wakes)));

        var first = Start(generation);
        var active = new TurnProxy(game, "AgentA", new BarrierTurnCoordinator(agentA, first));
        Assert.True(active.Play(generation));
        Assert.Single(queue.Commands);
        Assert.False(first.Record(generation, "AgentA"));
        clock.Advance(timeout - TimeSpan.FromTicks(1));
        Assert.False(first.Completion.IsCompleted);
        Assert.Equal(0, Volatile.Read(ref wakes));
        Assert.Equal(0, position);

        clock.Advance(TimeSpan.FromTicks(1));
        Assert.False(await first.Completion.WaitAsync(watchdog));
        clock.Advance(timeout);
        Assert.Equal(1, Volatile.Read(ref wakes));
        queue.Commands.Dequeue().Execute();
        Assert.Equal(1, position);
        var late = new Moq.Mock<IAgentTurnCoordinator>(Moq.MockBehavior.Strict);
        Assert.True(generations.IsCurrent(game, generation));
        Assert.False(new TurnProxy(game, "AgentB", new BarrierTurnCoordinator(late.Object, first)).Play(generation));
        late.VerifyNoOtherCalls();
        Assert.Empty(queue.Commands);
        const long next = generation + 1;
        generations.Advance(game, next);
        Assert.True(generations.IsCurrent(game, next));

        var second = Start(next);
        var delayed = new TurnProxy(game, "AgentB", new BarrierTurnCoordinator(agentB, second));
        Assert.False(delayed.Play(generation));
        Assert.Empty(queue.Commands);
        Assert.Equal(1, position);
        Assert.True(new TurnProxy(game, "AgentA", new BarrierTurnCoordinator(agentA, second)).Play(next));
        Assert.False(second.Completion.IsCompleted);
        Assert.True(delayed.Play(next));
        Assert.True(await second.Completion.WaitAsync(watchdog));
        clock.Advance(timeout);
        Assert.Equal(2, Volatile.Read(ref wakes));
        Assert.Equal(2, queue.Commands.Count);
        queue.Commands.Dequeue().Execute();
        queue.Commands.Dequeue().Execute();
        Assert.Equal(12, position);
        Assert.Empty(queue.Commands);
    }

    [Fact]
    public async Task UnsuccessfulDeliveryFreesTheAgentSlotForRetry()
    {
        var clock = new TurnClock();
        var wakes = 0;
        var barrier = new AgentResponseBarrier("game", 7, ["AgentA"], TimeSpan.FromSeconds(1), clock, new Scope(),
            new ActionCommand(() => Interlocked.Increment(ref wakes)));
        var target = new Moq.Mock<IAgentTurnCoordinator>(Moq.MockBehavior.Strict);
        var error = new InvalidOperationException();
        target.SetupSequence(x => x.Accept(Moq.It.IsAny<AgentActionMessage>())).Returns(false).Throws(error).Returns(true);
        var proxy = new TurnProxy("game", "AgentA", new BarrierTurnCoordinator(target.Object, barrier));
        Assert.False(proxy.Play(7));
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => proxy.Play(7)));
        Assert.False(barrier.Completion.IsCompleted);
        Assert.True(proxy.Play(7));
        Assert.True(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(proxy.Play(7));
        target.Verify(x => x.Accept(Moq.It.IsAny<AgentActionMessage>()), Moq.Times.Exactly(3));
        Assert.Equal(1, wakes);
    }

    [Fact]
    public async Task BarrierDoesNotWakeWhileAnAdmittedDeliveryIsStillInFlight()
    {
        var clock = new TurnClock();
        var wakes = 0;
        var barrier = new AgentResponseBarrier("game", 7, ["AgentA", "AgentB"], TimeSpan.FromSeconds(1), clock, new Scope(),
            new ActionCommand(() => Interlocked.Increment(ref wakes)));
        var target = new Moq.Mock<IAgentTurnCoordinator>(Moq.MockBehavior.Strict);
        var coordinator = new BarrierTurnCoordinator(target.Object, barrier);
        target.Setup(x => x.Accept(Moq.It.Is<AgentActionMessage>(m => m.AgentId == "AgentB"))).Returns(true);
        target.Setup(x => x.Accept(Moq.It.Is<AgentActionMessage>(m => m.AgentId == "AgentA"))).Returns(() =>
        {
            Assert.True(new TurnProxy("game", "AgentB", coordinator).Play(7));
            Assert.False(barrier.Completion.IsCompleted);
            Assert.Equal(0, Volatile.Read(ref wakes));
            return true;
        });

        Assert.True(new TurnProxy("game", "AgentA", coordinator).Play(7));
        Assert.True(await barrier.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, Volatile.Read(ref wakes));
    }

    [Fact]
    public async Task DeadlineAndLastReplyRaceToWakeExactlyOnce()
    {
        const long generation = 7;
        var timeout = TimeSpan.FromMilliseconds(50);
        var watchdog = TimeSpan.FromSeconds(5);
        var clock = new TurnClock();
        var wakes = 0;
        var barrier = new AgentResponseBarrier("game", generation, ["AgentA", "AgentB"], timeout, clock, new Scope(),
            new ActionCommand(() => Interlocked.Increment(ref wakes)));
        Assert.True(barrier.Record(generation, "AgentA"));
        clock.Advance(timeout - TimeSpan.FromTicks(1));
        Assert.False(barrier.Completion.IsCompleted);
        Assert.Equal(0, Volatile.Read(ref wakes));

        using var start = new Barrier(2);
        var reply = Task.Run(() =>
        {
            Assert.True(start.SignalAndWait(watchdog));
            return barrier.Record(generation, "AgentB");
        });
        var deadline = Task.Run(() =>
        {
            Assert.True(start.SignalAndWait(watchdog));
            clock.Advance(TimeSpan.FromTicks(1));
        });

        await Task.WhenAll(reply, deadline).WaitAsync(watchdog);
        Assert.Equal(await reply, await barrier.Completion.WaitAsync(watchdog));
        Assert.False(barrier.Record(generation, "AgentB"));
        clock.Advance(timeout);
        Assert.Equal(1, Volatile.Read(ref wakes));
    }

    private sealed class TurnProxy(string game, string agent, IAgentTurnCoordinator route)
    {
        public bool Play(long generation) => route.Accept(new AgentActionMessage(game, agent, generation,
            "Step", new Dictionary<string, JsonElement>()));
    }

    private sealed class TurnQueue : ICommandReceiver
    {
        public Queue<ICommand> Commands { get; } = new();
        public void Receive(ICommand command) => Commands.Enqueue(command);
    }

    [Fact]
    public async Task ReplyAndTimeoutWakeInTheirOwnGameScopesAfterSuspension()
    {
        var clock = new TurnClock();
        var timeout = TimeSpan.FromSeconds(1);
        AgentResponseBarrier Start(string game, TurnClock timer, Action<string> observe)
        {
            var scope = new Scope();
            new InSeparateScopeCommand(new ActionCommand(() =>
                IoC.Resolve<ICommand>("IoC.Register", "Game.Id", _ => game).Execute()), scope).Execute();
            scope.Freeze();
            return new AgentResponseBarrier("game", 1, ["agent"], timeout, timer, scope,
                new ActionCommand(() => observe(IoC.Resolve<string>("Game.Id"))));
        }

        string? first = null, second = null;
        var replied = Start("alpha", new TurnClock(), id => first = id);
        var silent = Start("beta", clock, id => second = id);
        Assert.False(replied.Completion.IsCompleted);
        Assert.False(silent.Completion.IsCompleted);
        await Task.Yield();
        Assert.True(replied.Record(1, "agent"));
        Assert.True(await replied.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        clock.Advance(timeout);
        Assert.False(await silent.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("alpha", first);
        Assert.Equal("beta", second);
    }

    private sealed class TurnClock : TimeProvider
    {
        private long _ticks;
        private TurnTimer? _timer;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Assert.Equal(Timeout.InfiniteTimeSpan, period);
            return _timer = new TurnTimer(checked(_ticks + dueTime.Ticks), () => callback(state));
        }

        public void Advance(TimeSpan delta)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(delta, TimeSpan.Zero);
            _ticks = checked(_ticks + delta.Ticks);
            _timer?.FireIfDue(_ticks);
        }
    }

    private sealed class TurnTimer(long deadline, Action callback) : ITimer
    {
        private int _closed;
        public void FireIfDue(long ticks)
        {
            if (ticks >= deadline && Interlocked.Exchange(ref _closed, 1) == 0) callback();
        }
        public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException("One-shot test timer.");
        public void Dispose() => Interlocked.Exchange(ref _closed, 1);
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
}