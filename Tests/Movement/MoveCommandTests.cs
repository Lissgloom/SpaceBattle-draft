using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class MoveCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenMovingIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new MoveCommand(null!));
    }

    [Fact]
    public void Execute_ShouldChangePosition_WhenValidInput()
    {
        var mockMoving = new Mock<IMoving>();
        mockMoving.SetupProperty(m => m.Position, new Point(12, 5));
        mockMoving.SetupGet(m => m.Velocity).Returns(new Vector(-4, 1));

        var command = new MoveCommand(mockMoving.Object);
        command.Execute();

        Assert.Equal(new Point(8, 6), mockMoving.Object.Position);
    }

    [Fact]
    public void Execute_ShouldThrowException_WhenPositionCannotBeRead()
    {
        var mockMoving = new Mock<IMoving>();
        var error = new InvalidOperationException();
        mockMoving.SetupGet(m => m.Position).Throws(error);
        mockMoving.SetupGet(m => m.Velocity).Returns(new Vector(-4, 1));

        var command = new MoveCommand(mockMoving.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        mockMoving.VerifySet(m => m.Position = It.IsAny<Point>(), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowException_WhenVelocityCannotBeRead()
    {
        var mockMoving = new Mock<IMoving>();
        mockMoving.SetupGet(m => m.Position).Returns(new Point(12, 5));
        var error = new NotSupportedException();
        mockMoving.SetupGet(m => m.Velocity).Throws(error);

        var command = new MoveCommand(mockMoving.Object);

        Assert.Same(error, Assert.Throws<NotSupportedException>(command.Execute));
        mockMoving.VerifySet(m => m.Position = It.IsAny<Point>(), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowException_WhenPositionCannotBeSet()
    {
        var mockMoving = new Mock<IMoving>();
        mockMoving.SetupGet(m => m.Position).Returns(new Point(12, 5));
        mockMoving.SetupGet(m => m.Velocity).Returns(new Vector(-4, 1));
        var error = new InvalidOperationException();
        mockMoving.SetupSet(m => m.Position = new Point(8, 6)).Throws(error);

        var command = new MoveCommand(mockMoving.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        mockMoving.VerifySet(m => m.Position = new Point(8, 6), Times.Once);
    }
}
