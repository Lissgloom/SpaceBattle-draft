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
        var error = new InvalidOperationException("Position unavailable");
        shooter.SetupGet(s => s.Position).Throws(error);
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        projectile.Verify(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowAndNotMutateProjectile_WhenVelocityCannotBeRead()
    {
        var projectile = new Mock<IWeaponized>();
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        var error = new InvalidOperationException("Velocity unavailable");
        shooter.SetupGet(s => s.Velocity).Throws(error);
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        projectile.Verify(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrowAndNotMutateProjectile_WhenDirectionCannotBeRead()
    {
        var projectile = new Mock<IWeaponized>();
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        shooter.SetupGet(s => s.Velocity).Returns(new Vector(2, 2));
        var error = new InvalidOperationException("Direction unavailable");
        shooter.SetupGet(s => s.Direction).Throws(error);
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        projectile.Verify(p => p.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()), Times.Never);
    }

    [Fact]
    public void Execute_ShouldThrow_WhenProjectileCannotBeRead()
    {
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(new Point(1, 1));
        shooter.SetupGet(s => s.Velocity).Returns(new Vector(2, 2));
        shooter.SetupGet(s => s.Direction).Returns(new Angle(1));
        var error = new InvalidOperationException("Initializer unavailable");
        shooter.SetupGet(s => s.Projectile).Throws(error);

        var command = new FireCommand(shooter.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
    }

    [Fact]
    public void Execute_ShouldThrow_WhenProjectilePropertyCannotBeSet()
    {
        var projectile = new Mock<IWeaponized>(MockBehavior.Strict);
        var position = new Point(1, 1);
        var velocity = new Vector(2, 2);
        var direction = new Angle(1);
        var error = new InvalidOperationException("Initialization rejected");
        projectile.Setup(p => p.Initialize(position, velocity, direction)).Throws(error);

        var shooter = new Mock<IShootable>();
        shooter.SetupGet(s => s.Position).Returns(position);
        shooter.SetupGet(s => s.Velocity).Returns(velocity);
        shooter.SetupGet(s => s.Direction).Returns(direction);
        shooter.SetupGet(s => s.Projectile).Returns(projectile.Object);

        var command = new FireCommand(shooter.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
        projectile.Verify(p => p.Initialize(position, velocity, direction), Times.Once);
    }
}
