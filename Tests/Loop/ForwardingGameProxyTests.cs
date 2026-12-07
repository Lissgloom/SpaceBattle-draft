using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class ForwardingGameProxyTests
{
    [Fact]
    public async Task ClosedMailboxRejectsWithoutDroppingProxyHead()
    {
        var scheduler = new GameScheduler(1, 1, TimeSpan.Zero, new FailOnceClock(), Fail);
        var game = scheduler.AddGame(new Scope(), 1);
        var other = scheduler.AddGame(new Scope(), 1);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        game.Receive(new EmptyCommand());
        other.Receive(new ActionCommand(() => closed.SetResult()));
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var proxy = new ForwardingGameProxy(game, 1);
        proxy.Receive(new EmptyCommand());
        proxy.Execute();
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
            toA.Execute(); toB.Execute();
            await allDelivered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            toA.Execute(); toB.Execute();
        }
        finally { a.SoftStop(); b.SoftStop(); }
        await Task.WhenAll(a.Completion, b.Completion).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, delivered);
        toA.Receive(new EmptyCommand());
        toA.Execute(); // stopped destination never accepts the retained head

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