using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class WorkerThreadTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EachCommandAndHandlerStartsInGameScope(bool fail)
    {
        var game = new Scope();
        var foreign = new Scope();
        var queue = new BoundedCommandQueue(2);
        var seen = new List<Scope>();
        void Switch() => IoC.Resolve<ICommand>("Scopes.Current.Set", foreign).Execute();
        void Observe() => seen.Add(IoC.Resolve<Scope>("Scopes.Current"));
        var first = new ActionCommand(() =>
        {
            Switch();
            if (fail) throw new InvalidOperationException();
        });
        queue.Push(first);
        queue.Push(new ActionCommand(Observe));
        queue.SoftStop();
        var worker = new ServerThread(new WorkerThreadLoop(queue, (failed, error) =>
        {
            Assert.Same(first, failed);
            Assert.IsType<InvalidOperationException>(error);
            Observe();
            Switch();
            return new ActionCommand(() =>
            {
                Observe();
                Switch();
            });
        }), game);
        worker.Start();
        await worker.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(Enumerable.Repeat(game, fail ? 3 : 1), seen);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EmptyMailboxWakesOnCommandOrStop(bool enqueue)
    {
        var queue = new BoundedCommandQueue(1);
        var result = new TaskCompletionSource<ICommand?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reader = new Thread(() => result.SetResult(queue.TakeUntilClosed())) { IsBackground = true };
        reader.Start();
        var command = new EmptyCommand();
        try
        {
            Assert.True(SpinWait.SpinUntil(() => reader.ThreadState.HasFlag(ThreadState.WaitSleepJoin), TimeSpan.FromSeconds(5)));
            if (enqueue)
            {
                queue.Push(command);
                Assert.Same(command, await result.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            }
            else
            {
                queue.HardStop();
                Assert.Null(await result.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            }
        }
        finally
        {
            queue.SoftStop();
            await result.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    [Fact]
    public void QueueRejectsInvalidInputAndFullOrClosedWritesWithoutLosingWork()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BoundedCommandQueue(0));
        var queue = new BoundedCommandQueue(1);
        var command = new EmptyCommand();
        Assert.Throws<ArgumentNullException>(() => queue.Push(null!));
        queue.Receive(command);
        Assert.Throws<InvalidOperationException>(() => queue.Push(new EmptyCommand()));
        Assert.Equal(1, queue.Size);
        queue.SoftStop();
        Assert.Throws<InvalidOperationException>(() => queue.Receive(new EmptyCommand()));
        Assert.Same(command, queue.Pull());
        Assert.Null(queue.TakeUntilClosed());
        Assert.Throws<InvalidOperationException>(() => queue.Pull());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StopChoosesWhetherToDrainCommandsAlreadyAccepted(bool soft)
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var queue = new BoundedCommandQueue(2);
        var worker = new ServerThread(new WorkerThreadLoop(queue, (_, ex) => new ActionCommand(() => throw ex)), new Scope());
        var executed = new List<int>();
        queue.Push(new ActionCommand(() =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
            executed.Add(1);
        }));
        queue.Push(new ActionCommand(() => executed.Add(2)));
        new StartServerThreadCommand(worker).Execute();
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            ICommand stop = soft ? new SoftStopCommand(queue) : new HardStopCommand(queue);
            stop.Execute();
            Assert.Throws<InvalidOperationException>(() => queue.Push(new EmptyCommand()));
        }
        finally
        {
            release.Set();
            await worker.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        }
        Assert.Equal(soft ? new[] { 1, 2 } : [1], executed);
    }

    [Fact]
    public async Task ParallelWorkersUseSeparateScopesAndRunAcceptedWorkInOrder()
    {
        var original = IoC.Resolve<Scope>("Scopes.Current");
        using var barrier = new Barrier(2);
        var first = Create(1);
        var second = Create(2);
        first.Worker.Start();
        second.Worker.Start();
        Assert.Same(original, IoC.Resolve<Scope>("Scopes.Current"));
        await Task.WhenAll(first.Worker.Completion, second.Worker.Completion).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new[] { 1, 10 }, first.Values);
        Assert.Equal(new[] { 2, 20 }, second.Values);

        (ServerThread Worker, List<int> Values) Create(int identity)
        {
            var scope = new Scope();
            var queue = new BoundedCommandQueue(2);
            var values = new List<int>();
            queue.Push(new ActionCommand(() =>
            {
                Assert.Same(scope, IoC.Resolve<Scope>("Scopes.Current"));
                IoC.Resolve<ICommand>("IoC.Register", "Tests.Loop.Identity", _ => identity).Execute();
                Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5)));
                values.Add(IoC.Resolve<int>("Tests.Loop.Identity"));
            }));
            queue.Push(new ActionCommand(() => values.Add(IoC.Resolve<int>("Tests.Loop.Identity") * 10)));
            queue.SoftStop();
            return (new ServerThread(new WorkerThreadLoop(queue, (_, ex) => new ActionCommand(() => throw ex)), scope), values);
        }
    }

    [Fact]
    public async Task FatalHandlerFailureFaultsCompletionWithBothErrors()
    {
        var commandError = new InvalidOperationException("command");
        var handlerError = new InvalidOperationException("handler");
        var queue = new BoundedCommandQueue(1);
        queue.Push(new ActionCommand(() => throw commandError));
        queue.SoftStop();
        var loop = new WorkerThreadLoop(queue, (_, _) => new ActionCommand(() => throw handlerError));
        var worker = new ServerThread(loop, new Scope());
        worker.Start();
        var error = await Assert.ThrowsAsync<AggregateException>(() => worker.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(new[] { commandError, handlerError }, error.InnerExceptions);
    }

    [Fact]
    public void WorkerRejectsMissingDependenciesAndCanOnlyFetchClaimedWork()
    {
        var queue = new BoundedCommandQueue(1);
        Assert.Throws<ArgumentNullException>(() => new WorkerThreadLoop(null!, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new WorkerThreadLoop(queue, null!));
        Assert.Throws<ArgumentNullException>(() => new StartServerThreadCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new SoftStopCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new HardStopCommand(null!));
        var loop = new WorkerThreadLoop(queue, (_, _) => new EmptyCommand());
        Assert.Throws<InvalidOperationException>(() => loop.FetchNext());
        var command = new EmptyCommand();
        queue.Push(command);
        Assert.True(loop.CanProceed());
        Assert.True(loop.CanProceed());
        Assert.Same(command, loop.FetchNext());
        queue.HardStop();
        Assert.False(loop.CanProceed());
    }
}