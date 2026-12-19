using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class RepeaterLifecycleTests
{
    [Fact]
    public void ZeroDoesNotExecuteOrScheduleAndNegativeIsRejected()
    {
        var step = new Mock<ICommand>(MockBehavior.Strict);
        var queue = new TestReceiver();
        var entry = new CommandInjectableCommand();
        new RepeaterCommand(step.Object, queue, entry, 0).Execute();
        Assert.Throws<ArgumentOutOfRangeException>(() => new RepeaterCommand(step.Object, queue, entry, -1));
        Assert.Empty(queue.Pending);
        step.VerifyNoOtherCalls();
    }

    [Fact]
    public void RunsAcrossQueueTurnsUntilStoppedInConstantTime()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var steps = 0;
        var repeater = new RepeaterCommand(new ActionCommand(() => steps++), queue, wrapper, 5);
        var state = new State(wrapper, queue, repeater);
        var start = new StartCommand(state);
        start.Execute();
        Assert.Throws<InvalidOperationException>(start.Execute);
        queue.Pending.Dequeue().Execute();
        queue.Pending.Dequeue().Execute();
        Assert.Equal(2, steps);
        new StopCommand(state).Execute();
        Assert.Null(state.ActiveCommand);
        Assert.Single(queue.Pending);
        queue.Pending.Dequeue().Execute();
        Assert.Equal(2, steps);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void RestartRequiresFreshProxyWhileStoppedEntryRemainsInFifo()
    {
        var queue = new TestReceiver();
        var first = new CommandInjectableCommand();
        var second = new CommandInjectableCommand();
        var step = new Mock<ICommand>();
        var state = new State(first, queue, step.Object);
        var start = new StartCommand(state);
        var stop = new StopCommand(state);
        start.Execute();
        stop.Execute();
        stop.Execute();
        first.Deactivate();

        Assert.Contains("fresh proxy", Assert.Throws<InvalidOperationException>(start.Execute).Message);
        Assert.Null(state.ActiveCommand);
        Assert.Same(first, Assert.Single(queue.Pending));

        state.Proxy = second;
        start.Execute();
        Assert.Same(second, state.ActiveCommand);
        Assert.Collection(queue.Pending, entry => Assert.Same(first, entry), entry => Assert.Same(second, entry));
        queue.Pending.Dequeue().Execute();
        step.Verify(x => x.Execute(), Times.Never);
        queue.Pending.Dequeue().Execute();
        step.Verify(x => x.Execute(), Times.Once);
    }

    [Fact]
    public void AStepThatStopsItsOwnProxyDoesNotEnqueueItAgain()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        IStoppable state = null!;
        var repeater = new RepeaterCommand(new ActionCommand(() => new StopCommand(state).Execute()), queue, wrapper, 3);
        var role = new State(wrapper, queue, repeater);
        state = role;
        new StartCommand(role).Execute();
        queue.Pending.Dequeue().Execute();
        Assert.Null(role.ActiveCommand);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void AThrowingStepPropagatesItsErrorWithoutEnqueueing()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var error = new InvalidOperationException("Step rejected");
        var attempts = 0;
        var repeater = new RepeaterCommand(new ActionCommand(() =>
        {
            if (++attempts == 1) throw error;
        }), queue, wrapper, 2);
        wrapper.Inject(repeater);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(wrapper.Execute));
        Assert.Empty(queue.Pending);
        wrapper.Execute();
        wrapper.Execute();
        Assert.Equal(1, attempts);
        Assert.Empty(queue.Pending);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FailedStepAllowsRestartAndCannotClearReplacement(bool restartDuringStep)
    {
        var queue = new TestReceiver();
        var first = new CommandInjectableCommand();
        var next = new CommandInjectableCommand();
        var state = new State(first, queue, new EmptyCommand());
        var start = new StartCommand(state);
        var failure = new InvalidOperationException("step failed");
        void Restart()
        {
            Assert.Null(state.ActiveCommand);
            state.Proxy = next;
            state.RepeatableCommand = new RepeaterCommand(new EmptyCommand(), queue, next, 1);
            start.Execute();
        }
        state.RepeatableCommand = new RepeaterCommand(new ActionCommand(() =>
        {
            if (restartDuringStep)
            {
                new StopCommand(state).Execute();
                Restart();
            }
            throw failure;
        }), queue, first, 3);

        start.Execute();
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(queue.Pending.Dequeue().Execute));
        if (!restartDuringStep) Restart();
        first.Execute();
        Assert.Same(next, state.ActiveCommand);
        Assert.Same(next, Assert.Single(queue.Pending));
        queue.Pending.Dequeue().Execute();
        Assert.Null(state.ActiveCommand);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void EmptyBudgetCompletesWithoutRunningStep()
    {
        var queue = new TestReceiver();
        var entry = new CommandInjectableCommand();
        var state = new State(entry, queue, new RepeaterCommand(new Mock<ICommand>(MockBehavior.Strict).Object, queue, entry, 0));
        new StartCommand(state).Execute();
        queue.Pending.Dequeue().Execute();
        Assert.Null(state.ActiveCommand);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void LimitStopsReschedulingAndExhaustedDecoratorIsInert()
    {
        var queue = new TestReceiver();
        var steps = 0;
        var wrapper = new CommandInjectableCommand();
        var repeater = new RepeaterCommand(new ActionCommand(() => steps++), queue, wrapper, 1);
        repeater.Execute();
        Assert.Equal(0, steps);
        wrapper.Inject(repeater);
        repeater.Execute();
        repeater.Execute();
        Assert.Equal(1, steps);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public async Task ConcurrentExecutionCannotReserveTheLastAttemptTwice()
    {
        using var entered = new Barrier(2);
        using var release = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(5);
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var steps = 0;
        var repeater = new RepeaterCommand(new ActionCommand(() =>
        {
            if (Interlocked.Increment(ref steps) != 1) return;
            Assert.True(entered.SignalAndWait(timeout));
            Assert.True(release.Wait(timeout));
        }), queue, wrapper, 1);
        wrapper.Inject(repeater);
        var worker = Task.Run(wrapper.Execute);
        try
        {
            Assert.True(entered.SignalAndWait(timeout));
            Assert.Throws<InvalidOperationException>(wrapper.Execute);
        }
        finally
        {
            release.Set();
            await worker.WaitAsync(timeout);
        }
        wrapper.Execute();
        Assert.Equal(1, steps);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void RecursiveExecutionDoesNotConsumeAnExtraAttempt()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var steps = 0;
        var repeater = new RepeaterCommand(new ActionCommand(() =>
        {
            if (++steps == 1) Assert.Throws<InvalidOperationException>(wrapper.Execute);
        }), queue, wrapper, 2);
        wrapper.Inject(repeater);
        wrapper.Execute();
        Assert.Same(wrapper, queue.Pending.Dequeue());
        wrapper.Execute();
        Assert.Equal(2, steps);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public async Task StopOnAnotherThreadDuringTheStepPreventsRequeue()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(5);
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var repeater = new RepeaterCommand(new ActionCommand(() =>
        {
            entered.Set();
            Assert.True(release.Wait(timeout));
        }), queue, wrapper, 2);
        var state = new State(wrapper, queue, repeater);
        new StartCommand(state).Execute();
        var command = queue.Pending.Dequeue();
        var worker = Task.Run(command.Execute);
        try
        {
            Assert.True(entered.Wait(timeout));
            new StopCommand(state).Execute();
        }
        finally
        {
            release.Set();
            await worker.WaitAsync(timeout);
        }
        repeater.Execute();
        Assert.Null(state.ActiveCommand);
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void InvalidQueueWrapperIsRejectedBeforeMutation()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var state = new Mock<IStartable>();
        state.SetupGet(x => x.RepeatableCommand).Returns(new EmptyCommand());
        state.SetupGet(x => x.Injectable).Returns(wrapper);
        state.SetupGet(x => x.QueuedCommand).Returns(new EmptyCommand());
        state.SetupGet(x => x.Receiver).Returns(queue);
        Assert.Throws<ArgumentException>(new StartCommand(state.Object).Execute);
        Assert.Empty(queue.Pending);
        Assert.Throws<InvalidOperationException>(wrapper.Execute);
    }

    [Fact]
    public void RepeaterCannotBeStartedOnAnUnrelatedProxy()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var repeater = new RepeaterCommand(new EmptyCommand(), queue, new CommandInjectableCommand(), 2);
        var role = new State(wrapper, queue, repeater);
        Assert.Throws<ArgumentException>(new StartCommand(role).Execute);
        Assert.Empty(queue.Pending);
        Assert.Null(role.ActiveCommand);
        Assert.Throws<InvalidOperationException>(wrapper.Execute);
    }

    [Fact]
    public void FailedPublicationRestoresInactiveStateAndCancelsQueuedEntry()
    {
        var queue = new TestReceiver();
        var wrapper = new CommandInjectableCommand();
        var step = new Mock<ICommand>();
        var state = new State(wrapper, queue, step.Object) { FailPublication = true };
        Assert.Throws<InvalidOperationException>(new StartCommand(state).Execute);
        Assert.Null(state.ActiveCommand);
        Assert.Throws<InvalidOperationException>(() => wrapper.Inject(step.Object));
        queue.Pending.Dequeue().Execute();
        step.Verify(x => x.Execute(), Times.Never);
    }

    private sealed class TestReceiver : ICommandReceiver
    {
        public Queue<ICommand> Pending { get; } = new();
        public void Receive(ICommand command) => Pending.Enqueue(command);
    }

    private sealed class State(CommandInjectableCommand wrapper, ICommandReceiver receiver, ICommand work) : IStartable, IStoppable
    {
        private ICommandInjectable? _active;
        public bool FailPublication { get; init; }
        public ICommand RepeatableCommand { get; set; } = work;
        public CommandInjectableCommand Proxy { get; set; } = wrapper;
        public ICommandInjectable Injectable => Proxy;
        public ICommand QueuedCommand => Proxy;
        public ICommandReceiver Receiver => receiver;
        public ICommandInjectable? ActiveCommand
        {
            get => _active;
            set
            {
                _active = value;
                if (value is not null && FailPublication) throw new InvalidOperationException();
            }
        }
    }
}