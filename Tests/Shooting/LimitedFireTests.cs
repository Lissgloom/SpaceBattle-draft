using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class LimitedFireTests : IocFixture
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void FireReservesBeforeResolvingShooterAndRestoresOnRejectedPublication(int rounds, bool duplicate)
    {
        new RegisterIoCDependencyShootCommand().Execute();
        var registry = IoC.Resolve<ProjectileRegistry>("Shooting.Registry");
        var id = Guid.NewGuid();
        var existingPosition = new Point(9, 9);
        var position = new Point(2, 3);
        var velocity = new Vector(-1, 4);
        var direction = new Angle(1, 8);
        if (duplicate) IoC.Resolve<IWeaponized>("Shooting.Initializer", id).Initialize(existingPosition, velocity, direction);
        var source = new object();
        var ammo = new LimitedAmmunition(rounds);
        var creations = 0;
        var shooter = new Mock<IShootable>(MockBehavior.Strict);
        shooter.SetupGet(x => x.Position).Returns(position);
        shooter.SetupGet(x => x.Velocity).Returns(velocity);
        shooter.SetupGet(x => x.Direction).Returns(direction);
        shooter.SetupGet(x => x.Projectile).Returns(() =>
        {
            Assert.Equal(0, ammo.Remaining);
            creations++;
            return IoC.Resolve<IWeaponized>("Shooting.Initializer", id);
        });
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IAmmunition", args =>
        {
            Assert.Same(source, Assert.Single(args));
            return ammo;
        }).Execute();
        var adaptations = 0;
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IShootable", args =>
        {
            Assert.Same(source, Assert.Single(args));
            adaptations++;
            return shooter.Object;
        }).Execute();

        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.FireWithAmmo"));
        var fire = IoC.Resolve<ICommand>("Commands.FireWithAmmo", source);
        Assert.Equal(0, adaptations);
        Assert.Equal(rounds, ammo.Remaining);

        if (rounds == 0 || duplicate) Assert.Throws<InvalidOperationException>(fire.Execute);
        else fire.Execute();

        Assert.Equal(rounds, adaptations);
        Assert.Equal(rounds, creations);
        Assert.Equal(duplicate ? 1 : 0, ammo.Remaining);
        if (rounds == 0) Assert.Throws<KeyNotFoundException>(() => registry.Get(id));
        else
        {
            var published = registry.Get(id);
            Assert.Equal(new ProjectileInitialState(duplicate ? existingPosition : position, velocity, direction), published);
            if (!duplicate) Assert.Equal(new Point(1, 7), published.Position + published.Velocity);
        }
    }

    [Fact]
    public void CompetingReservationFailsWhileLastRoundIsHeld()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LimitedAmmunition(-1));
        var ammo = new LimitedAmmunition(1);
        Assert.Throws<ArgumentNullException>(() => ammo.WithRound(null!));
        var failure = new NotSupportedException();
        Assert.Same(failure, Assert.Throws<NotSupportedException>(() => ammo.WithRound(() =>
        {
            var attempt = Task.Factory.StartNew(() => Assert.Throws<InvalidOperationException>(() =>
                ammo.WithRound(() => throw new NotSupportedException("Must not execute."))),
                CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            attempt.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            throw failure;
        })));
        Assert.Equal(1, ammo.Remaining);
    }
}
