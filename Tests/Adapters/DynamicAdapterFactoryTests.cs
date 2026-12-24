using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public interface ITestUnsupportedMethodAdapter
{
    void DoWork();
}

public class DynamicAdapterFactoryTests : IocFixture
{
    public interface IPropertyTypes
    {
        int Number { get; }
        string? Label { get; }
    }

    [Fact]
    public void GetterUsesRoleTypeAndPropagatesStrategyFailureUnchanged()
    {
        var adapter = new DynamicAdapterFactory<IPropertyTypes>().Create(new GameItem());
        var failure = new InvalidOperationException("Property strategy failed.");
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Number", _ => "not an integer").Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Label", _ => null!).Execute();
        Assert.Throws<InvalidCastException>(() => _ = adapter.Number);
        Assert.Null(adapter.Label);
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Number", _ => throw failure).Execute();
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => _ = adapter.Number));
    }
    [Fact]
    public void Create_ThrowsArgumentNullException_WhenItemIsNull()
    {
        var factory = new DynamicAdapterFactory<IMoving>();
        Assert.Throws<ArgumentNullException>(() => factory.Create(null!));
    }

    [Fact]
    public void Adapter_DelegatesGetterAndSetter_ToIoCPropertyStrategies()
    {
        var item = new GameItem();
        item.SetProperty("Position", new Point(12, 5));
        item.SetProperty("Velocity", new Vector(-4, 1));

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Position",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Position")).Execute();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Position.Set",
            (object[] args) =>
            {
                var target = (IGameItem)args[0];
                var value = args[1];
                return new ActionCommand(() => target.SetProperty("Position", value));
            }).Execute();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Velocity",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Velocity")).Execute();

        var factory = new DynamicAdapterFactory<IMoving>();
        var adapter = factory.Create(item);

        new AdapterTestMoveCommand(adapter).Execute();

        Assert.Equal(new Point(8, 6), item.GetProperty("Position"));
    }

    [Fact]
    public void Adapter_PropagatesIoCException_WhenPropertyStrategyMissing()
    {
        var item = new GameItem();
        var adapter = new DynamicAdapterFactory<IMoving>().Create(item);

        Assert.Equal("Dependency 'Properties.Position' is not registered.",
            Assert.Throws<KeyNotFoundException>(() => _ = adapter.Position).Message);
    }

    [Fact]
    public void FactoryRejectsNonPropertyMethodBeforeCreatingAdapter()
    {
        var error = Assert.Throws<TypeInitializationException>(() => new DynamicAdapterFactory<ITestUnsupportedMethodAdapter>());
        Assert.IsType<NotSupportedException>(error.InnerException);
    }

    private sealed class ActionCommand(Action action) : SpaceBattle.Lib.ICommand
    {
        public void Execute() => action();
    }
}
