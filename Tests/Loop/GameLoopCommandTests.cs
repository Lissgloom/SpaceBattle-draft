using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class GameLoopCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenLoopIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new GameLoopCommand(null!));
    }

    [Fact]
    public void Execute_ProcessesCommandsWhileCanProceedIsTrue()
    {
        var taskMock = new Mock<ICommand>();
        var signals = new Queue<bool>([true, true, false]);

        var loopMock = new Mock<IGameLoop>();
        loopMock.Setup(l => l.CanProceed()).Returns(() => signals.Dequeue());
        loopMock.Setup(l => l.FetchNext()).Returns(taskMock.Object);

        new GameLoopCommand(loopMock.Object).Execute();

        taskMock.Verify(t => t.Execute(), Times.Exactly(2));
    }

    [Fact]
    public void Execute_DoesNotFetch_WhenCanProceedIsInitiallyFalse()
    {
        var loopMock = new Mock<IGameLoop>();
        loopMock.Setup(l => l.CanProceed()).Returns(false);

        new GameLoopCommand(loopMock.Object).Execute();

        loopMock.Verify(l => l.FetchNext(), Times.Never);
    }

    [Fact]
    public void Execute_RedirectsToErrorHandler_AndContinuesOnException()
    {
        var brokenTask = new Mock<ICommand>();
        var testException = new InvalidOperationException("Engine crash simulation");
        brokenTask.Setup(t => t.Execute()).Throws(testException);

        var nextTask = new Mock<ICommand>();
        var errorHandler = new Mock<ICommand>();

        var signals = new Queue<bool>([true, true, false]);
        var commands = new Queue<ICommand>([brokenTask.Object, nextTask.Object]);

        var loopMock = new Mock<IGameLoop>();
        loopMock.Setup(l => l.CanProceed()).Returns(() => signals.Dequeue());
        loopMock.Setup(l => l.FetchNext()).Returns(() => commands.Dequeue());
        loopMock.Setup(l => l.HandleError(brokenTask.Object, testException)).Returns(errorHandler.Object);

        new GameLoopCommand(loopMock.Object).Execute();

        errorHandler.Verify(h => h.Execute(), Times.Once);
        nextTask.Verify(t => t.Execute(), Times.Once);
    }
}
