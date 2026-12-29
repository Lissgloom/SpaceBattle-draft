using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class ShootRegistrationTests : IocFixture
{
    [Fact]
    public void SameIdentifierIsIndependentInTwoGameScopes()
    {
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var first = new Scope(parent);
        var second = new Scope(parent);
        var id = Guid.NewGuid();
        var target = new GameItem();
        var position = new Point(2, 3);
        var velocity = new Vector(0, 1);
        var angle = new Angle(1, 4);
        ProjectileRegistry RegisterAndFire(Scope scope)
        {
            ProjectileRegistry registry = null!;
            new InSeparateScopeCommand(new ActionCommand(() =>
            {
                new RegisterIoCDependencyShootCommand().Execute();
                registry = IoC.Resolve<ProjectileRegistry>("Shooting.Registry");
                Assert.Same(registry, IoC.Resolve<ProjectileRegistry>("Shooting.Registry"));
                Assert.Throws<KeyNotFoundException>(() => registry.Get(id));
                var role = new Mock<IShootable>();
                role.SetupGet(x => x.Position).Returns(position);
                role.SetupGet(x => x.Velocity).Returns(velocity);
                role.SetupGet(x => x.Direction).Returns(angle);
                role.SetupGet(x => x.Projectile).Returns(() => IoC.Resolve<IWeaponized>("Shooting.Initializer", id));
                IoC.Resolve<ICommand>("IoC.Register", "Adapters.IShootable", args =>
                {
                    Assert.Same(target, Assert.Single(args));
                    return role.Object;
                }).Execute();
                IoC.Resolve<ICommand>("Commands.Fire", target).Execute();
                Assert.Equal(new ProjectileInitialState(position, velocity, angle), registry.Get(id));
                Assert.Throws<InvalidOperationException>(() => new RegisterIoCDependencyShootCommand().Execute());
                Assert.Same(registry, IoC.Resolve<ProjectileRegistry>("Shooting.Registry"));
            }), scope).Execute();
            return registry;
        }

        Assert.NotSame(RegisterAndFire(first), RegisterAndFire(second));
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ProjectileRegistry>("Shooting.Registry"));
    }

    [Fact]
    public void InvalidArgumentsNeverInvokeAdapter()
    {
        new RegisterIoCDependencyShootCommand().Execute();
        var calls = 0;
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IShootable", _ => { calls++; return new Mock<IShootable>().Object; }).Execute();
        foreach (var args in new object[][] { [], [null!], [new GameItem(), new GameItem()] })
            Assert.Contains("Commands.Fire", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.Fire", args)).Message);
        Assert.Equal(0, calls);
        Assert.Contains("Shooting.Registry", Assert.Throws<ArgumentException>(() => IoC.Resolve<ProjectileRegistry>("Shooting.Registry", 1)).Message);
        foreach (var args in new object[][] { [], [null!], [1], [Guid.NewGuid(), 1] })
            Assert.Contains("Shooting.Initializer", Assert.Throws<ArgumentException>(() => IoC.Resolve<IWeaponized>("Shooting.Initializer", args)).Message);
    }
}