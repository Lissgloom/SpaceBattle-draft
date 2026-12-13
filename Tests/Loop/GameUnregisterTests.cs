using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class GameUnregisterTests
{
    [Fact]
    public async Task RemovalReleasesIdleAndQueuedGamesButWaitsForClaimedQuantum()
    {
        var timeout = TimeSpan.FromSeconds(10);
        var scheduler = new GameScheduler(1, 8, timeout, TimeProvider.System,
            (_, error) => new ActionCommand(() => throw error));
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var activeScope = new Scope();
        var queuedScope = new Scope();
        var completed = false;
        var forbidden = new ActionCommand(() => throw new InvalidOperationException("Removed work ran."));
        try
        {
            var active = scheduler.AddGame(activeScope, 1);
            active.Receive(new ActionCommand(() =>
            {
                entered.Set();
                Assert.True(release.Wait(timeout));
                completed = true;
            }));
            Assert.True(entered.Wait(timeout));
            active.Receive(forbidden);
            var queued = scheduler.AddGame(queuedScope, 1);
            queued.Receive(forbidden);
            Assert.True(queued.TryUnregister());
            Assert.False(queued.TryUnregister());
            queued.Pause();
            queued.Wake();
            Assert.Equal(1, scheduler.RegisteredGameCount);
            Assert.True(scheduler.AddGame(queuedScope, 1).TryUnregister());
            Assert.True(active.TryUnregister());
            Assert.Equal(1, scheduler.RegisteredGameCount);
            Assert.Equal(ForwardingResult.Closed, active.TryForward(forbidden, () => { }));
            Assert.Throws<InvalidOperationException>(() => active.Receive(forbidden));
            Assert.Throws<InvalidOperationException>(() => scheduler.AddGame(activeScope, 1));

            var fence = scheduler.AddGame(new Scope(), 1);
            var drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            fence.Receive(new ActionCommand(() => drained.SetResult()));
            release.Set();
            await drained.Task.WaitAsync(timeout);
            Assert.True(completed);
            Assert.True(fence.TryUnregister());
            Assert.True(scheduler.AddGame(activeScope, 1).TryUnregister());
        }
        finally
        {
            release.Set();
            scheduler.SoftStop();
            await scheduler.Completion.WaitAsync(timeout);
        }
        Assert.Equal(0, scheduler.RegisteredGameCount);
    }
}