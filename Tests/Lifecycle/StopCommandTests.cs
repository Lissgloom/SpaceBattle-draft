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
    public void Execute_InjectsReplacementAndClearsActiveCommand()
    {
        var injectableMock = new Mock<ICommandInjectable>();
        var replacement = new EmptyCommand();

        var stoppable = new Mock<IStoppable>();
        stoppable.SetupProperty(s => s.ActiveCommand, injectableMock.Object);
        stoppable.SetupGet(s => s.ReplacementCommand).Returns(replacement);

        var stop = new StopCommand(stoppable.Object);
        stop.Execute();
        stop.Execute();

        injectableMock.Verify(i => i.Inject(replacement), Times.Once());
        Assert.Null(stoppable.Object.ActiveCommand);
        Assert.Null(Record.Exception(() => replacement.Execute()));
    }

    [Fact]
    public void Execute_DoesNothing_WhenCommandNotStarted()
    {
        var stoppable = new Mock<IStoppable>();
        stoppable.SetupProperty(s => s.ActiveCommand, (ICommandInjectable?)null);
        stoppable.SetupGet(s => s.ReplacementCommand).Returns(new EmptyCommand());

        new StopCommand(stoppable.Object).Execute();
        stoppable.VerifyGet(s => s.ReplacementCommand, Times.Never);
        Assert.Null(stoppable.Object.ActiveCommand);
    }

    [Fact]
    public void Execute_ThrowsArgumentNullException_WhenReplacementIsNull()
    {
        var stoppable = new Mock<IStoppable>();
        stoppable.SetupProperty(s => s.ActiveCommand, new Mock<ICommandInjectable>().Object);
        stoppable.SetupGet(s => s.ReplacementCommand).Returns((ICommand)null!);

        Assert.Throws<ArgumentNullException>(() => new StopCommand(stoppable.Object).Execute());
    }
}
