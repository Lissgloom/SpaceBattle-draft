using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class GameSchedulerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SliceYieldsToReadyGameAcrossIntBoundary(bool timeLimit)
    {
        var clock = new TestClock();
        var scheduler = new GameScheduler(1, timeLimit ? 8 : 1, TimeSpan.FromTicks(timeLimit ? 3 : 10), clock, Rethrow);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var order = new List<int>();
        var first = scheduler.AddGame(new Scope(), 1);
        var second = scheduler.AddGame(new Scope(), 1);
        try
        {
            first.Receive(new ActionCommand(() =>
            {
                entered.Set();
                Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
                clock.Advance();
                order.Add(1);
            }));
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            first.Receive(new ActionCommand(() => order.Add(3)));
            Assert.Throws<InvalidOperationException>(() => first.Receive(new EmptyCommand()));
            second.Receive(new ActionCommand(() => order.Add(2)));
        }
        finally
        {
            scheduler.SoftStop();
            release.Set();
            await scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        }
        Assert.Equal(new[] { 1, 2, 3 }, order);
        Assert.True(clock.GetTimestamp() > int.MaxValue);
    }

    [Fact]
    public async Task ParallelGamesAreIsolatedAndStopDrainsPausedWork()
    {
        var scheduler = new GameScheduler(2, 8, TimeSpan.FromSeconds(1), TimeProvider.System, Rethrow);
        using var parallel = new Barrier(2);
        var scopeA = new Scope();
        var scopeB = new Scope();
        var a = scheduler.AddGame(scopeA, 2);
        var b = scheduler.AddGame(scopeB, 2);
        var active = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int seen = 0;
        try
        {
            Assert.Throws<InvalidOperationException>(() => scheduler.AddGame(scopeA, 1));
            a.Pause();
            a.Receive(new ActionCommand(() => Execute(scopeA)));
            b.Receive(new ActionCommand(() => Execute(scopeB)));
            a.Wake();
            await active.Task.WaitAsync(TimeSpan.FromSeconds(10));
            a.Pause();
            a.Receive(new ActionCommand(() => Interlocked.Increment(ref seen)));
            Assert.Equal(2, Volatile.Read(ref seen));
        }
        finally
        {
            scheduler.SoftStop();
            await scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        }
        Assert.Equal(3, seen);
        Assert.Throws<InvalidOperationException>(() => a.Receive(new EmptyCommand()));
        Assert.Throws<InvalidOperationException>(() => a.Wake());

        void Execute(Scope expected)
        {
            Assert.Same(expected, IoC.Resolve<Scope>("Scopes.Current"));
            Interlocked.Increment(ref seen);
            Assert.True(parallel.SignalAndWait(TimeSpan.FromSeconds(5)));
            active.TrySetResult();
        }
    }

    [Fact]
    public async Task FailedRetryAfterImplementationSwapIsReportedWithoutLosingRemainingWork()
    {
        var failure = new InvalidOperationException("command");
        var handlerFailure = new InvalidOperationException("replacement");
        var attempts = 0;
        Action implementation = () => throw failure;
        var operation = new ActionCommand(() => { attempts++; implementation(); });
        var scheduler = new GameScheduler(1, 2, TimeSpan.Zero, new TestClock(),
            (failed, _) => new ActionCommand(() =>
            {
                implementation = () => throw handlerFailure;
                failed.Execute();
            }));
        var game = scheduler.AddGame(new Scope(), 2);
        var ran = false;
        game.Receive(operation);
        game.Receive(new ActionCommand(() => ran = true));
        scheduler.SoftStop();
        var error = await Assert.ThrowsAsync<AggregateException>(() => scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(new[] { failure, handlerFailure }, Assert.IsType<AggregateException>(Assert.Single(error.InnerExceptions)).InnerExceptions);
        Assert.Equal(2, attempts);
        Assert.True(ran);
    }

    [Fact]
    public async Task InfrastructureFailureIsReportedAndOtherGamesDrain()
    {
        var clock = new TestClock();
        var scheduler = new GameScheduler(1, 2, TimeSpan.Zero, clock, Rethrow);
        var broken = scheduler.AddGame(new Scope(), 1);
        var healthy = scheduler.AddGame(new Scope(), 1);
        var ran = false;
        clock.FailNextRead();
        broken.Receive(new ActionCommand(() => throw new Xunit.Sdk.XunitException("Broken slice must not run.")));
        healthy.Receive(new ActionCommand(() => ran = true));
        scheduler.SoftStop();

        var error = await Assert.ThrowsAsync<AggregateException>(() => scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Same(clock.Failure, Assert.Single(error.InnerExceptions));
        Assert.True(ran);
    }

    [Fact]
    public void RejectsInvalidOptionsBeforeStartingWorkers()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameScheduler(0, 1, TimeSpan.Zero, TimeProvider.System, Rethrow));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameScheduler(1, 0, TimeSpan.Zero, TimeProvider.System, Rethrow));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameScheduler(1, 1, TimeSpan.FromTicks(-1), TimeProvider.System, Rethrow));
        Assert.Throws<ArgumentNullException>(() => new GameScheduler(1, 1, TimeSpan.Zero, null!, Rethrow));
        Assert.Throws<ArgumentNullException>(() => new GameScheduler(1, 1, TimeSpan.Zero, TimeProvider.System, null!));
    }

    [Fact]
    public async Task FailedCommandCannotLeakItsScopeIntoHandlerOrNextCommand()
    {
        var anchor = new RedirectingScope(new Scope()).Anchor;
        var scope = new Scope(anchor);
        scope.Freeze();
        var error = new InvalidOperationException("Command failed after changing scope.");
        var scheduler = new GameScheduler(1, 2, TimeSpan.FromDays(1), TimeProvider.System, (_, failure) =>
        {
            Assert.Same(error, failure);
            Assert.Same(scope, IoC.Resolve<Scope>("Scopes.Current"));
            return new ActionCommand(() => IoC.Resolve<ICommand>("Scopes.Current.Set", new Scope()).Execute());
        });
        var game = scheduler.AddGame(scope, 2);
        var ran = false;
        try
        {
            game.Pause();
            game.Receive(new ActionCommand(() =>
            {
                IoC.Resolve<ICommand>("Scopes.Current.Set", new Scope()).Execute();
                throw error;
            }));
            game.Receive(new ActionCommand(() =>
            {
                Assert.Same(scope, IoC.Resolve<Scope>("Scopes.Current"));
                ran = true;
            }));
        }
        finally
        {
            scheduler.SoftStop();
            await scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        }
        Assert.True(ran);
    }

    [Fact]
    public async Task HandlerFactoryCannotRedirectExecutionToAnotherGame()
    {
        var a = new Scope();
        var b = new Scope();
        var seen = new List<Scope>();
        void RecordScope() => seen.Add(IoC.Resolve<Scope>("Scopes.Current"));
        var scheduler = new GameScheduler(1, 2, TimeSpan.FromMinutes(1), TimeProvider.System, (_, _) =>
        {
            RecordScope();
            IoC.Resolve<ICommand>("Scopes.Current.Set", b).Execute();
            return new ActionCommand(RecordScope);
        });
        try
        {
            var game = scheduler.AddGame(a, 2);
            scheduler.AddGame(b, 1);
            game.Pause();
            game.Receive(new ActionCommand(() => throw new InvalidOperationException()));
            game.Receive(new ActionCommand(RecordScope));
        }
        finally
        {
            scheduler.SoftStop();
            await scheduler.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        }
        Assert.Equal(3, seen.Count);
        Assert.NotSame(b, seen[1]);
        Assert.All(seen, scope => Assert.Same(a, scope));
    }

    private static ICommand Rethrow(ICommand _, Exception error) => new ActionCommand(() => throw error);

    private sealed class TestClock : TimeProvider
    {
        private long _timestamp = int.MaxValue - 1L;
        private int _failNext;
        public Exception Failure { get; } = new InvalidOperationException("Clock unavailable.");
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Interlocked.Exchange(ref _failNext, 0) == 1
            ? throw Failure : Volatile.Read(ref _timestamp);
        public void Advance() => Interlocked.Add(ref _timestamp, 4);
        public void FailNextRead() => Volatile.Write(ref _failNext, 1);
    }
}