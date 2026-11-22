using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public interface ITestUnsupportedMethodAdapter
{
    void DoWork();
}

public class DynamicAdapterFactoryTests : IocFixture
{
    [Fact]
    public void Create_ThrowsArgumentNullException_WhenItemIsNull()
    {
        var factory = new DynamicAdapterFactory<IMoving>(Ioc);
        Assert.Throws<ArgumentNullException>(() => factory.Create(null!));
    }

    [Fact]
    public void Adapter_DelegatesGetterAndSetter_ToIoCPropertyStrategies()
    {
        var item = new GameItem();
        item.SetProperty("Position", new Point(12, 5));
        item.SetProperty("Velocity", new Vector(-4, 1));

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Position",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Position")).Execute();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Position.Set",
            (object[] args) =>
            {
                var target = (IGameItem)args[0];
                var value = args[1];
                return new ActionCommand(() => target.SetProperty("Position", value));
            }).Execute();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Velocity",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Velocity")).Execute();

        var factory = new DynamicAdapterFactory<IMoving>(Ioc);
        var adapter = factory.Create(item);

        new MoveCommand(adapter).Execute();

        Assert.Equal(new Point(8, 6), item.GetProperty("Position"));
    }

    [Fact]
    public void Adapter_PropagatesIoCException_WhenPropertyStrategyMissing()
    {
        var item = new GameItem();
        var adapter = new DynamicAdapterFactory<IMoving>(Ioc).Create(item);

        Assert.ThrowsAny<Exception>(() => _ = adapter.Position);
    }

    [Fact]
    public void Adapter_ThrowsNotSupportedException_WhenNonPropertyMethodInvoked()
    {
        var item = new GameItem();
        var adapter = new DynamicAdapterFactory<ITestUnsupportedMethodAdapter>(Ioc).Create(item);

        Assert.Throws<NotSupportedException>(() => adapter.DoWork());
    }

    private sealed class ActionCommand(Action action) : SpaceBattle.Lib.ICommand
    {
        public void Execute() => action();
    }
}
