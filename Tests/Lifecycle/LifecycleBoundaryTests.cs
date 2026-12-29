using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class LifecycleBoundaryTests
{
    [Fact] public void ReceiverFailureDoesNotPublishActiveState()
    {
        var target = new Mock<IStartable>();
        var receiver = new Mock<ICommandReceiver>();
        var injectable = new CommandInjectableCommand();
        var work = new Mock<ICommand>();
        target.SetupGet(x => x.RepeatableCommand).Returns(work.Object);
        target.SetupGet(x => x.Injectable).Returns(injectable);
        target.SetupGet(x => x.QueuedCommand).Returns(injectable);
        target.SetupGet(x => x.Receiver).Returns(receiver.Object);
        var error = new InvalidOperationException("Queue rejected entry");
        receiver.Setup(x => x.Receive(injectable)).Throws(error);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => new StartCommand(target.Object).Execute()));
        target.VerifySet(x => x.ActiveCommand = It.IsAny<ICommandInjectable>(), Times.Never);
        injectable.Execute();
        work.Verify(x => x.Execute(), Times.Never);
    }

    [Fact] public async Task InjectionDoesNotChangeTheDelegateAlreadyExecuting()
    {
        var injectable = new CommandInjectableCommand();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeout = TimeSpan.FromSeconds(5);
        var completed = 0;
        var replacement = 0;
        injectable.Inject(new ActionCommand(() =>
        {
            entered.SetResult();
            release.Task.WaitAsync(timeout).GetAwaiter().GetResult();
            Interlocked.Increment(ref completed);
        }));
        var executing = Task.Run(injectable.Execute);
        try
        {
            await entered.Task.WaitAsync(timeout);
            injectable.Inject(new ActionCommand(() => replacement++));
            injectable.Execute();
            Assert.Equal(1, replacement);
            Assert.Equal(0, Volatile.Read(ref completed));
        }
        finally
        {
            release.TrySetResult();
            await executing.WaitAsync(timeout);
        }
        Assert.Equal(1, completed);
    }
}