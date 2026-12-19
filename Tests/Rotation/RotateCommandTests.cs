using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RotateCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenRotatingIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RotateCommand(null!));
    }

    [Fact]
    public void Execute_ShouldRotate_WhenValidInput()
    {
        var mockRotating = new Mock<IRotating>();
        mockRotating.SetupProperty(m => m.Angle, new Angle(1));
        mockRotating.SetupGet(m => m.AngularVelocity).Returns(new Angle(1));

        var command = new RotateCommand(mockRotating.Object);
        command.Execute();

        Assert.Equal(new Angle(2), mockRotating.Object.Angle);
    }

    [Fact]
    public void Execute_ShouldThrowException_WhenAngleCannotBeRead()
    {
        var mockRotating = new Mock<IRotating>();
        var error = new InvalidOperationException();
        mockRotating.SetupGet(m => m.Angle).Throws(error);

        var command = new RotateCommand(mockRotating.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        mockRotating.VerifySet(m => m.Angle = It.IsAny<Angle>(), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowException_WhenAngularVelocityCannotBeRead()
    {
        var mockRotating = new Mock<IRotating>();
        mockRotating.SetupGet(m => m.Angle).Returns(new Angle(1));
        var error = new NotSupportedException();
        mockRotating.SetupGet(m => m.AngularVelocity).Throws(error);

        var command = new RotateCommand(mockRotating.Object);

        Assert.Same(error, Assert.Throws<NotSupportedException>(command.Execute));
        mockRotating.VerifySet(m => m.Angle = It.IsAny<Angle>(), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowException_WhenAngleCannotBeSet()
    {
        var mockRotating = new Mock<IRotating>();
        mockRotating.SetupGet(m => m.Angle).Returns(new Angle(1));
        mockRotating.SetupGet(m => m.AngularVelocity).Returns(new Angle(1));
        var error = new InvalidOperationException();
        mockRotating.SetupSet(m => m.Angle = new Angle(2)).Throws(error);

        var command = new RotateCommand(mockRotating.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        mockRotating.VerifySet(m => m.Angle = new Angle(2), Times.Once);
    }
}
