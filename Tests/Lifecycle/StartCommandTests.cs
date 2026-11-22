using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class StartCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenStartableIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StartCommand(null!));
    }

    [Fact]
    public void Execute_InjectsRepeatableStoresReferenceAndEnqueuesWrapper()
    {
        var repeatable = new Mock<ICommand>().Object;
        var injectable = new Mock<ICommandInjectable>();
        var queued = new Mock<ICommand>().Object;
        var receiver = new Mock<ICommandReceiver>();

        var startable = new Mock<IStartable>();
        startable.SetupGet(s => s.RepeatableCommand).Returns(repeatable);
        startable.SetupGet(s => s.Injectable).Returns(injectable.Object);
        startable.SetupGet(s => s.QueuedCommand).Returns(queued);
        startable.SetupGet(s => s.Receiver).Returns(receiver.Object);

        new StartCommand(startable.Object).Execute();

        injectable.Verify(i => i.Inject(repeatable), Times.Once());
        startable.VerifySet(s => s.ActiveCommand = injectable.Object, Times.Once());
        receiver.Verify(r => r.Receive(queued), Times.Once());
    }

    [Fact]
    public void Execute_ShouldThrow_WhenAnyRequiredPropertyIsNull()
    {
        var startable = new Mock<IStartable>();
        startable.SetupGet(s => s.RepeatableCommand).Returns((ICommand)null!);

        Assert.Throws<ArgumentNullException>(() => new StartCommand(startable.Object).Execute());
    }
}
