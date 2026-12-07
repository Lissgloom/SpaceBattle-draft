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
        receiver.Setup(x => x.Receive(injectable)).Throws<InvalidOperationException>();
        Assert.Throws<InvalidOperationException>(() => new StartCommand(target.Object).Execute());
        target.VerifySet(x => x.ActiveCommand = It.IsAny<ICommandInjectable>(), Times.Never);
        injectable.Execute();
        work.Verify(x => x.Execute(), Times.Never);
    }

    [Fact] public void InjectionAndExecutionCanRunConcurrently()
    {
        var injectable = new CommandInjectableCommand();
        int count = 0;
        var command = new ActionCommand(() => Interlocked.Increment(ref count));
        injectable.Inject(command);
        Parallel.For(0, 10000, _ => { injectable.Inject(command); injectable.Execute(); });
        Assert.Equal(10000, count);
    }
}