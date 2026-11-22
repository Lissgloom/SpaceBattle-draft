using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyAutoAdapterCommandTests : IocFixture
{
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenAssembliesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCDependencyAutoAdapterCommand(Ioc, null!));
    }

    [Fact]
    public void DiscoverCommands_FindsOnlyEligibleCommandsWithSingleInterfaceConstructor()
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand(Ioc);
        var discovered = registrar.DiscoverCommands();

        Assert.Contains(discovered, d =>
            d.CommandType == typeof(MoveCommand) &&
            d.CommandDependencyName == "Commands.SpaceBattle.Lib.MoveCommand" &&
            d.AdapterDependencyName == "Adapter.SpaceBattle.Lib.IMovingAdapter");

        Assert.Contains(discovered, d =>
            d.CommandType == typeof(RotateCommand) &&
            d.CommandDependencyName == "Commands.SpaceBattle.Lib.RotateCommand" &&
            d.AdapterDependencyName == "Adapter.SpaceBattle.Lib.IRotatingAdapter");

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

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Angle",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Angle")).Execute();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Angle.Set",
            (object[] args) =>
            {
                var target = (IGameItem)args[0];
                var value = args[1];
                return new DelegateCommand(() => target.SetProperty("Angle", value));
            }).Execute();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.AngularVelocity",
            (object[] args) => ((IGameItem)args[0]).GetProperty("AngularVelocity")).Execute();

        new RegisterIoCDependencyAutoAdapterCommand(Ioc).Execute();

        var adapter = Ioc.Resolve<IRotating>("Adapter.SpaceBattle.Lib.IRotatingAdapter", item);
        Assert.NotNull(adapter);

        var rotateCmd = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.SpaceBattle.Lib.RotateCommand", item);
        Assert.IsType<RotateCommand>(rotateCmd);

        rotateCmd.Execute();

        Assert.Equal(new Angle(3), item.GetProperty("Angle"));
    }

    [Fact]
    public void RegisteredAdapterStrategy_Throws_WhenItemArgumentMissing()
    {
        new RegisterIoCDependencyAutoAdapterCommand(Ioc).Execute();

        Assert.Throws<ArgumentException>(
            () => Ioc.Resolve<IRotating>("Adapter.SpaceBattle.Lib.IRotatingAdapter"));
    }

    private sealed class DelegateCommand(Action action) : SpaceBattle.Lib.ICommand
    {
        public void Execute() => action();
    }
}
