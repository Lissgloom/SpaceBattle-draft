using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class StopCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenStoppableIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StopCommand(null!));
    }

    [Fact]
    public void Execute_DeactivatesProxyAndClearsActiveCommand()
    {
        var injectableMock = new Mock<ICommandInjectable>();
        var stoppable = new Mock<IStoppable>();
        stoppable.SetupProperty(s => s.ActiveCommand, injectableMock.Object);

        var stop = new StopCommand(stoppable.Object);
        stop.Execute();
        stop.Execute();

        injectableMock.Verify(i => i.Deactivate(), Times.Once());
        Assert.Null(stoppable.Object.ActiveCommand);
    }

    [Fact]
    public void Execute_DoesNothing_WhenCommandNotStarted()
    {
        var stoppable = new Mock<IStoppable>();
        stoppable.SetupProperty(s => s.ActiveCommand, (ICommandInjectable?)null);

        new StopCommand(stoppable.Object).Execute();

        stoppable.VerifySet(s => s.ActiveCommand = It.IsAny<ICommandInjectable>(), Times.Never);
        Assert.Null(stoppable.Object.ActiveCommand);
    }
}
