using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class ShootBoundaryTests
{
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)]
    public void InvalidInitialStateNeverCallsInitializer(int invalid)
    {
        var target = new Mock<IShootable>();
        var initializer = new Mock<IWeaponized>(MockBehavior.Strict);
        target.SetupGet(x => x.Position).Returns(invalid == 0 ? null! : new Point(1, 2));
        target.SetupGet(x => x.Velocity).Returns(invalid == 1 ? null! : invalid == 4 ? new Vector(1) : new Vector(1, 2));
        target.SetupGet(x => x.Direction).Returns(invalid == 2 ? null! : new Angle(1));
        target.SetupGet(x => x.Projectile).Returns(invalid == 3 ? null! : initializer.Object);
        if (invalid == 4)
            Assert.Throws<ArgumentException>(new FireCommand(target.Object).Execute);
        else
            Assert.Throws<ArgumentNullException>(new FireCommand(target.Object).Execute);
        initializer.VerifyNoOtherCalls();
    }
}