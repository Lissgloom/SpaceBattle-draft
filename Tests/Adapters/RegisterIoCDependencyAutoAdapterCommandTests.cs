using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyAutoAdapterCommandTests : IocFixture
{
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenAssembliesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCDependencyAutoAdapterCommand(null!));
    }

    [Fact]
    public void DiscoverCommands_FindsOnlyEligibleCommandsWithSingleInterfaceConstructor()
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]);
        var discovered = registrar.DiscoverCommands();

        Assert.Contains(discovered, d =>
            d.CommandType == typeof(AdapterTestMoveCommand) &&
            d.CommandDependencyName == "Commands.AdapterTestMove" &&
            d.AdapterDependencyName == "Adapters.IMoving");

        Assert.Contains(discovered, d =>
            d.CommandType == typeof(AdapterTestRotateCommand) &&
            d.CommandDependencyName == "Commands.AdapterTestRotate" &&
            d.AdapterDependencyName == "Adapters.IRotating");

        Assert.DoesNotContain(discovered, d => d.CommandType == typeof(MacroCommand));
        Assert.DoesNotContain(discovered, d => d.CommandType == typeof(EmptyCommand));
        Assert.DoesNotContain(discovered, d => d.CommandType == typeof(InSeparateScopeCommand));
    }

    [Fact]
    public void Execute_RegistersCompiledAdapterAndCommandStrategies_EndToEnd()
    {
        var item = new GameItem();
        item.SetProperty("Angle", new Angle(1));
        item.SetProperty("AngularVelocity", new Angle(2));

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Angle",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Angle")).Execute();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Angle.Set",
            (object[] args) =>
            {
                var target = (IGameItem)args[0];
                var value = args[1];
                return new DelegateCommand(() => target.SetProperty("Angle", value));
            }).Execute();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.AngularVelocity",
            (object[] args) => ((IGameItem)args[0]).GetProperty("AngularVelocity")).Execute();

        new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]).Execute();

        var adapter = IoC.Resolve<IRotating>("Adapters.IRotating", item);
        Assert.NotNull(adapter);

        var rotateCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.AdapterTestRotate", item);
        Assert.IsType<AdapterTestRotateCommand>(rotateCmd);

        rotateCmd.Execute();

        Assert.Equal(new Angle(3), item.GetProperty("Angle"));
    }

    [Fact]
    public void RegisteredAdapterStrategy_Throws_WhenItemArgumentMissing()
    {
        new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]).Execute();

        Assert.Throws<ArgumentException>(
            () => IoC.Resolve<IRotating>("Adapters.IRotating"));
    }

    private sealed class DelegateCommand(Action action) : SpaceBattle.Lib.ICommand
    {
        public void Execute() => action();
    }
}
