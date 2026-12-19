using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class ForwardingGameProxyTests
{
    [Fact]
    public void InlineAndStaleSignalsDoNotReenterOrDeliverTwice()
    {
        var first = new EmptyCommand();
        var second = new EmptyCommand();
        var delivered = new List<ICommand>();
        Action stale = null!;
        Action ready = null!;
        var attempts = 0;
        var proxy = new ForwardingGameProxy(new Route((command, retry) =>
        {
            switch (++attempts)
            {
                case 1: stale = retry; retry(); retry(); Assert.Equal(1, attempts); return ForwardingResult.Full;
                case 3: ready = retry; return ForwardingResult.Full;
                default: delivered.Add(command); return ForwardingResult.Accepted;
            }
        }), 2);
        proxy.Receive(first);
        proxy.Receive(second);
        proxy.Execute();
        stale();
        Assert.Same(first, Assert.Single(delivered));
        ready();
        ready();
        Assert.Equal(new ICommand[] { first, second }, delivered);
    }

    [Fact]
    public async Task ConcurrentRetryAndReceiveCompleteWhileRouteIsStillInFlight()
    {
        var timeout = TimeSpan.FromSeconds(5);
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource<Action>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new EmptyCommand();
        var second = new EmptyCommand();
        var delivered = new List<ICommand>();
        var attempts = 0;
        var proxy = new ForwardingGameProxy(new Route((command, retry) =>
        {
            if (Interlocked.Increment(ref attempts) == 1)
            {
                entered.SetResult(retry);
                Assert.True(release.Wait(timeout + timeout));
                return ForwardingResult.Full;
            }
            delivered.Add(command);
            return ForwardingResult.Accepted;
        }), 2);
        proxy.Receive(first);
        var forward = Task.Run(proxy.Execute);
        try
        {
            var retry = await entered.Task.WaitAsync(timeout);
            await Task.Run(() => { retry(); proxy.Receive(second); proxy.Execute(); }).WaitAsync(timeout);
            Assert.Equal(1, Volatile.Read(ref attempts));
        }
        finally
        {
            release.Set();
            await forward.WaitAsync(timeout);
        }
        Assert.Equal(new ICommand[] { first, second }, delivered);
    }

    [Fact]
    public async Task FailedRetryKeepsFifoAndAllowsExplicitRecovery()
    {
        var error = new InvalidOperationException("Retry failed.");
        Action ready = null!;
        var attempts = 0;
        var proxy = new ForwardingGameProxy(new Route((_, retry) =>
        {
            switch (++attempts)
            {
                case 1: ready = retry; return ForwardingResult.Full;
                case 2: throw error;
                case 3: return (ForwardingResult)99;
                default: return ForwardingResult.Closed;
            }
        }), 2);
        var first = new EmptyCommand();
        var second = new EmptyCommand();
        proxy.Receive(first);
        proxy.Receive(second);
        proxy.Execute();
        Assert.Same(error, Assert.Throws<InvalidOperationException>(ready));
        Assert.Equal("Unknown forwarding result.", Assert.Throws<InvalidOperationException>(proxy.Execute).Message);
        proxy.Execute();
        Assert.Equal(new ICommand[] { first, second }, await proxy.Closed.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    private sealed class Route(Func<ICommand, Action, ForwardingResult> forward) : IForwardingRoute
    {
        public ForwardingResult TryForward(ICommand command, Action retryWhenReady) => forward(command, retryWhenReady);
    }
    [Fact]
    public async Task ClosedMailboxCompletesProxyWithUndeliveredCommands()
    {
        var scheduler = new GameScheduler(1, 1, TimeSpan.Zero, new FailOnceClock(), Fail);
        var game = scheduler.AddGame(new Scope(), 1);
        var other = scheduler.AddGame(new Scope(), 1);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        game.Receive(new EmptyCommand());
        other.Receive(new ActionCommand(() => closed.SetResult()));
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var proxy = new ForwardingGameProxy(game, 1);
        var undelivered = new EmptyCommand();
        proxy.Receive(undelivered);
        proxy.Execute();
        Assert.Same(undelivered, Assert.Single(await proxy.Closed.WaitAsync(TimeSpan.FromSeconds(5))));
        Assert.Throws<InvalidOperationException>(() => game.Receive(new EmptyCommand()));
        scheduler.SoftStop();
        await Assert.ThrowsAsync<AggregateException>(() => scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
    }
    [Fact]
    public async Task CrossedFullDestinationsDoNotBlockWorkersOrLoseMessages()
    {
        var a = new GameScheduler(1, 1, TimeSpan.Zero, TimeProvider.System, Fail);
        var b = new GameScheduler(1, 1, TimeSpan.Zero, TimeProvider.System, Fail);
        var gameA = a.AddGame(new Scope(), 1);
        var gameB = b.AddGame(new Scope(), 1);
        var oldA = a.AddGame(new Scope(), 2);
        var oldB = b.AddGame(new Scope(), 2);
        var toA = new ForwardingGameProxy(gameA, 1);
        var toB = new ForwardingGameProxy(gameB, 1);
        gameA.Pause(); gameB.Pause();
        var drainedA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var drainedB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allDelivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        gameA.Receive(new ActionCommand(() => drainedA.SetResult()));
        gameB.Receive(new ActionCommand(() => drainedB.SetResult()));
        using var barrier = new Barrier(2);
        var doneA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var doneB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var delivered = 0;
        toA.Receive(new ActionCommand(Delivered));
        toB.Receive(new ActionCommand(Delivered));
        oldA.Receive(new ActionCommand(() => Attempt(toB, doneA)));
        oldB.Receive(new ActionCommand(() => Attempt(toA, doneB)));
        try
        {
            await Task.WhenAll(doneA.Task, doneB.Task).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(0, Volatile.Read(ref delivered));
            gameA.Wake(); gameB.Wake();
            await Task.WhenAll(drainedA.Task, drainedB.Task).WaitAsync(TimeSpan.FromSeconds(5));
            await allDelivered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            toA.Execute(); toB.Execute();
        }
        finally { a.SoftStop(); b.SoftStop(); }
        await Task.WhenAll(a.Completion, b.Completion).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, delivered);
        var undelivered = new EmptyCommand();
        toA.Receive(undelivered);
        toA.Execute();
        Assert.Same(undelivered, Assert.Single(await toA.Closed.WaitAsync(TimeSpan.FromSeconds(5))));

        void Delivered()
        {
            if (Interlocked.Increment(ref delivered) == 2) allDelivered.SetResult();
        }

        void Attempt(ForwardingGameProxy proxy, TaskCompletionSource done)
        {
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5)));
            proxy.Execute();
            done.SetResult();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClosingFullDestinationSchedulesTerminalRetryAndPreservesFifo(bool stopScheduler)
    {
        var scheduler = new GameScheduler(2, 1, TimeSpan.Zero, TimeProvider.System, Fail);
        var game = scheduler.AddGame(new Scope(), 1);
        var source = scheduler.AddGame(new Scope(), 1);
        var fullCommandRan = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        game.Pause();
        game.Receive(new ActionCommand(fullCommandRan.SetResult));
        var proxy = new ForwardingGameProxy(game, 2);
        var first = new EmptyCommand();
        var second = new EmptyCommand();
        proxy.Receive(first);
        proxy.Receive(second);
        Assert.Throws<InvalidOperationException>(() => proxy.Receive(new EmptyCommand()));
        source.Receive(new ActionCommand(() => { proxy.Execute(); attempted.SetResult(); }));
        try
        {
            await attempted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(proxy.Closed.IsCompleted);
            proxy.Execute();
            if (stopScheduler) scheduler.SoftStop();
            else game.SoftStop();
            Assert.Equal(new ICommand[] { first, second }, await proxy.Closed.WaitAsync(TimeSpan.FromSeconds(5)));
            await fullCommandRan.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Throws<InvalidOperationException>(() => proxy.Receive(new EmptyCommand()));
            proxy.Execute();
        }
        finally { scheduler.SoftStop(); }
        await scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task HostRequeuesOnlyUndeliveredTailAfterFullDestinationCloses()
    {
        var timeout = TimeSpan.FromSeconds(5);
        var scheduler = new GameScheduler(1, 1, TimeSpan.Zero, TimeProvider.System, Fail);
        var sourceScope = new Scope();
        var destinationScope = new Scope();
        var source = scheduler.AddGame(sourceScope, 2);
        var destination = scheduler.AddGame(destinationScope, 1);
        var proxy = new ForwardingGameProxy(destination, 3);
        var attempted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var executed = new List<(int, Scope)>();
        void Record(int id) => executed.Add((id, IoC.Resolve<Scope>("Scopes.Current")));
        var second = new ActionCommand(() => Record(2));
        var third = new ActionCommand(() => Record(3));
        try
        {
            destination.Pause();
            proxy.Receive(new ActionCommand(() => { Record(1); drained.SetResult(); }));
            proxy.Receive(second);
            proxy.Receive(third);
            source.Receive(new ActionCommand(() => { proxy.Execute(); attempted.SetResult(); }));
            await attempted.Task.WaitAsync(timeout);
            Assert.False(proxy.Closed.IsCompleted);

            destination.SoftStop();
            var tail = await proxy.Closed.WaitAsync(timeout);
            Assert.Equal(new ICommand[] { second, third }, tail);
            await drained.Task.WaitAsync(timeout);
            foreach (var command in tail) source.Receive(command);
        }
        finally
        {
            scheduler.SoftStop();
            await scheduler.Completion.WaitAsync(timeout);
        }
        Assert.Equal([(1, destinationScope), (2, sourceScope), (3, sourceScope)], executed);
    }

    [Fact]
    public void ProxyAndRouteRejectInvalidArguments()
    {
        var scheduler = new GameScheduler(1, 1, TimeSpan.Zero, TimeProvider.System, Fail);
        var game = scheduler.AddGame(new Scope(), 1);
        try
        {
            Assert.Throws<ArgumentNullException>(() => new ForwardingGameProxy(null!, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ForwardingGameProxy(game, 0));
            var proxy = new ForwardingGameProxy(game, 1);
            Assert.Throws<ArgumentNullException>(() => proxy.Receive(null!));
            Assert.Throws<ArgumentNullException>(() => game.TryForward(null!, proxy.Execute));
            Assert.Throws<ArgumentNullException>(() => game.TryForward(new EmptyCommand(), null!));
        }
        finally { scheduler.SoftStop(); }
    }

    private static ICommand Fail(ICommand _, Exception error) => new ActionCommand(() => throw error);

    private sealed class FailOnceClock : TimeProvider
    {
        private bool _first = true;
        public override long GetTimestamp()
        {
            if (!_first) return 0;
            _first = false;
            throw new InvalidOperationException("Clock failed.");
        }
    }
}