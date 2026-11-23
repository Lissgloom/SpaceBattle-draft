using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class RotateBoundaryTests
{
    [Fact] public void DifferentDenominatorsDoNotWriteAngle()
    {
        var target = new Mock<IRotating>();
        target.SetupGet(x => x.Angle).Returns(new Angle(1, 8));
        target.SetupGet(x => x.AngularVelocity).Returns(new Angle(1, 16));
        Assert.Throws<ArgumentException>(() => new RotateCommand(target.Object).Execute());
        target.VerifySet(x => x.Angle = It.IsAny<Angle>(), Times.Never);
    }

    [Fact] public void NullAngleDoesNotWriteAngle()
    {
        var target = new Mock<IRotating>();
        target.SetupGet(x => x.AngularVelocity).Returns(new Angle(1));
        Assert.Throws<ArgumentNullException>(() => new RotateCommand(target.Object).Execute());
        target.VerifySet(x => x.Angle = It.IsAny<Angle>(), Times.Never);
    }
}