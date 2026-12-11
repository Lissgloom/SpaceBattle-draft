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
        var repeater = new RepeaterCommand(new ActionCommand(() => throw error), queue, wrapper, 3);
        wrapper.Inject(repeater);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(wrapper.Execute));
        Assert.Empty(queue.Pending);
    }

    [Fact]
    public void LimitStopsReschedulingAndExhaustedDecoratorIsInert()
    {
        var queue = new TestReceiver();
        var steps = 0;
        var repeater = new RepeaterCommand(new ActionCommand(() => steps++), queue, new CommandInjectableCommand(), 1);
        repeater.Execute();
        repeater.Execute();
        Assert.Equal(1, steps);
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
        public ICommand RepeatableCommand => work;
        public ICommandInjectable Injectable => wrapper;
        public ICommand QueuedCommand => wrapper;
        public ICommandReceiver Receiver => receiver;
        public ICommand ReplacementCommand => new EmptyCommand();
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