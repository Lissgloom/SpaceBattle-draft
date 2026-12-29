using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class ShotTransactionTests : IocFixture
{
    [Fact]
    public void WithdrawalFailureKeepsRegistrationError()
    {
        var closed = new InvalidOperationException("closed");
        var cleanup = new IOException("withdraw");
        var context = new Mock<ITransactionContext>();
        context.Setup(x => x.OnRollback(It.IsAny<Action>())).Throws(closed);
        var projectile = new Mock<ICompensableProjectileInitializer>();
        projectile.Setup(x => x.Withdraw()).Throws(cleanup);
        var shooter = Mock.Of<IShootable>(s => s.Position == new Point(1) && s.Velocity == new Vector(2)
            && s.Direction == new Angle(3) && s.Projectile == projectile.Object);
        var failure = Assert.Throws<AggregateException>(() => new FireCommand(shooter).Apply(context.Object));
        Assert.Equal([closed, cleanup], failure.InnerExceptions);
    }

    [Theory]
    [InlineData("publish")]
    [InlineData("step")]
    [InlineData("commit")]
    [InlineData("initializer")]
    [InlineData("ammo")]
    [InlineData("fire")]
    [InlineData("closed")]
    public void ShotFollowsTransaction(string mode)
    {
        new RegisterIoCDependencyShootCommand().Execute();
        var registry = IoC.Resolve<ProjectileRegistry>("Shooting.Registry");
        var id = Guid.NewGuid();
        var other = Guid.NewGuid();
        new ProjectileInitializer(registry, other).Initialize(new Point(1), new Vector(2), new Angle(3));
        var ammo = new LimitedAmmunition(1);
        var shooter = new Mock<IShootable>();
        shooter.SetupGet(x => x.Position).Returns(new Point(1));
        shooter.SetupGet(x => x.Velocity).Returns(new Vector(2));
        shooter.SetupGet(x => x.Direction).Returns(new Angle(3));
        shooter.SetupGet(x => x.Projectile).Returns(mode == "initializer"
            ? Mock.Of<IWeaponized>() : new ProjectileInitializer(registry, id));
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IShootable", _ => shooter.Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IAmmunition", _ =>
            mode == "ammo" ? Mock.Of<IAmmunition>() : ammo).Execute();
        if (mode == "fire")
            IoC.Resolve<ICommand>("IoC.Register", "Commands.Fire", _ => new EmptyCommand()).Execute();
        var fire = IoC.Resolve<ICommand>("Commands.FireWithAmmo", new object());
        var failure = new InvalidOperationException(mode);
        var item = new Mock<IAtomicGameItem>();
        if (mode == "publish")
            item.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>())).Throws(failure);
        var journal = new TransactionalGameItem(item.Object);
        void Run() => journal.ExecuteInTransaction(new MacroCommand([fire, new ActionCommand(() =>
        {
            Assert.Equal(0, ammo.Remaining);
            Assert.NotNull(registry.Get(id));
            if (mode == "step") throw failure;
        })]));
        if (mode == "closed")
        {
            var context = new Mock<ITransactionContext>();
            context.Setup(x => x.OnRollback(It.IsAny<Action>())).Throws(failure);
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(() =>
                Assert.IsAssignableFrom<ITransactionalOperation>(fire).Apply(context.Object)));
            Assert.Throws<KeyNotFoundException>(() => registry.Get(id));
            Assert.Equal(1, ammo.Remaining);
        }
        else if (mode == "commit")
        {
            Run();
            Assert.Equal(0, ammo.Remaining);
            Assert.NotNull(registry.Get(id));
        }
        else
        {
            if (mode is "publish" or "step") Assert.Same(failure, Assert.Throws<InvalidOperationException>(Run));
            else Assert.Throws<NotSupportedException>(Run);
            Assert.Equal(1, ammo.Remaining);
            Assert.Throws<KeyNotFoundException>(() => registry.Get(id));
        }
        Assert.NotNull(registry.Get(other));
    }
}
