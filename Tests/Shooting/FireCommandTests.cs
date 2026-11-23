using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class FireCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenShootableIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new FireCommand(null!));
    }

    [Fact]
    public void Execute_ShouldInitializeProjectileWithShooterParams()
    {
        var pos = new Point(1, 1);
        var vel = new Vector(2, 2);
        var dir = new Angle(2);

        var projectile = new Mock<IWeaponized>();
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(pos);
        shooter.SetupGet(s => s.Velocity).Returns(vel);
        shooter.SetupGet(s => s.Direction).Returns(dir);
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);
        command.Execute();

        projectile.Verify(p => p.Initialize(pos, vel, dir), Times.Once);
    }

    [Fact]
    public void Execute_ShouldThrowAndNotMutateProjectile_WhenPositionCannotBeRead()
    {
        var projectile = new Mock<IWeaponized>();
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Throws<Exception>();
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.ThrowsAny<Exception>(() => command.Execute());
        projectile.Verify(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowAndNotMutateProjectile_WhenVelocityCannotBeRead()
    {
        var projectile = new Mock<IWeaponized>();
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        shooter.SetupGet(s => s.Velocity).Throws<Exception>();
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.ThrowsAny<Exception>(() => command.Execute());
        projectile.Verify(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowAndNotMutateProjectile_WhenDirectionCannotBeRead()
    {
        var projectile = new Mock<IWeaponized>();
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        shooter.SetupGet(s => s.Velocity).Returns(new Vector(2, 2));
        shooter.SetupGet(s => s.Direction).Throws<Exception>();
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.ThrowsAny<Exception>(() => command.Execute());
        projectile.Verify(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrow_WhenProjectileCannotBeRead()
    {
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        shooter.SetupGet(s => s.Velocity).Returns(new Vector(2, 2));
        shooter.SetupGet(s => s.Direction).Returns(new Angle(1));
        shooter.SetupGet(s => s.Projectile).Throws<Exception>();

        var command = new FireCommand(shooter.Object);

        Assert.ThrowsAny<Exception>(() => command.Execute());
    }

    [Fact]
    public void Execute_ShouldThrow_WhenProjectilePropertyCannotBeSet()
    {
        var projectile = new Mock<IWeaponized>();
        projectile.Setup(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>())).Throws<Exception>();

        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        shooter.SetupGet(s => s.Velocity).Returns(new Vector(2, 2));
        shooter.SetupGet(s => s.Direction).Returns(new Angle(1));
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.ThrowsAny<Exception>(() => command.Execute());
    }
}
