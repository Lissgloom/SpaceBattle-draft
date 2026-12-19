using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class MoveBoundaryTests
{
    [Theory]
    [InlineData(int.MaxValue, 1)]
    [InlineData(int.MinValue, -1)]
    public void OverflowDoesNotWritePosition(int coordinate, int delta)
    {
        var original = new Point(5, coordinate);
        var target = new Mock<IMoving>();
        target.SetupProperty(x => x.Position, original);
        target.SetupGet(x => x.Velocity).Returns(new Vector(1, delta));

        Assert.Throws<OverflowException>(() => new MoveCommand(target.Object).Execute());

        Assert.Same(original, target.Object.Position);
        target.VerifySet(x => x.Position = It.IsAny<Point>(), Times.Never);
    }

    [Fact] public void DifferentDimensionsDoNotWritePosition()
    {
        var target = new Mock<IMoving>();
        target.SetupGet(x => x.Position).Returns(new Point(1, 2, 3));
        target.SetupGet(x => x.Velocity).Returns(new Vector(1, 2));
        Assert.Throws<ArgumentException>(() => new MoveCommand(target.Object).Execute());
        target.VerifySet(x => x.Position = It.IsAny<Point>(), Times.Never);
    }

    [Fact] public void NullVelocityDoesNotWritePosition()
    {
        var target = new Mock<IMoving>();
        target.SetupGet(x => x.Position).Returns(new Point(1));
        Assert.Throws<ArgumentNullException>(() => new MoveCommand(target.Object).Execute());
        target.VerifySet(x => x.Position = It.IsAny<Point>(), Times.Never);
    }
}