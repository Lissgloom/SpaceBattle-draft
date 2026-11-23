using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class AdapterScopeTests : IocFixture
{
    [Fact] public void ProxyUsesExecutionScopeNotCreationScope()
    {
        var item = new GameItem();
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Angle", _ => new Angle(1)).Execute();
        var adapter = new DynamicAdapterFactory<IRotating>().Create(item);
        Assert.Equal(new Angle(1), adapter.Angle);
        var child = IoC.Resolve<Scope>("Scopes.New");
        new InSeparateScopeCommand(new ActionCommand(() => {
            IoC.Resolve<ICommand>("IoC.Register", "Properties.Angle", _ => new Angle(2)).Execute();
            Assert.Equal(new Angle(2), adapter.Angle);
        }), child).Execute();
        Assert.Equal(new Angle(1), adapter.Angle);
    }

    [Fact] public void DefaultDiscoveryDoesNotRequireFeatureCommands()
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand();
        Assert.DoesNotContain(registrar.DiscoverCommands(), x => x.CommandType == typeof(MacroCommand));
        registrar.Execute();
    }
}