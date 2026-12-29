using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class AmmunitionContractTests : IocFixture
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectedInitializerLeavesRegistryEmptyAndRoundAvailableForRetry(bool custom)
    {
        new RegisterIoCDependencyShootCommand().Execute();
        var id = Guid.Parse("36c24a52-aa76-41a3-a91e-c6583e2e87bb");
        var registry = IoC.Resolve<ProjectileRegistry>("Shooting.Registry");
        var ammo = new LimitedAmmunition(1);
        var rejected = true;
        var error = new InvalidOperationException("Publication rejected");
        if (custom)
        {
            Register("Shooting.Initializer", args =>
            {
                var publisher = new ProjectileInitializer(registry, (Guid)Assert.Single(args));
                var role = new Mock<IWeaponized>();
                role.Setup(x => x.Initialize(It.IsAny<Point>(), It.IsAny<Vector>(), It.IsAny<Angle>()))
                    .Callback<Point, Vector, Angle>((p, v, a) =>
                    {
                        Assert.Equal(0, ammo.Remaining);
                        if (rejected) throw error;
                        publisher.Initialize(p, v, a);
                    });
                return role.Object;
            });
        }
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(x => x.Position).Returns(new Point(1, 2));
        shooter.SetupGet(x => x.Velocity).Returns(new Vector(0, 3));
        shooter.SetupGet(x => x.Direction).Returns(new Angle(2));
        shooter.SetupGet(x => x.Projectile).Returns(() =>
            IoC.Resolve<IWeaponized>("Shooting.Initializer", rejected && !custom ? Guid.Empty : id));
        Register("Adapters.IShootable", _ => shooter.Object);
        Register("Adapters.IAmmunition", _ => ammo);
        var fire = IoC.Resolve<ICommand>("Commands.FireWithAmmo", new object());
        if (custom) Assert.Same(error, Assert.Throws<InvalidOperationException>(fire.Execute));
        else Assert.Throws<ArgumentException>(fire.Execute);
        Assert.Throws<KeyNotFoundException>(() => registry.Get(id));
        Assert.Throws<KeyNotFoundException>(() => registry.Get(Guid.Empty));
        Assert.Equal(1, ammo.Remaining);
        rejected = false;
        fire.Execute();
        Assert.Equal(0, ammo.Remaining);
        Assert.Equal(new ProjectileInitialState(new Point(1, 2), new Vector(0, 3), new Angle(2)), registry.Get(id));
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}
