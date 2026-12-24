using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class AdapterScopeTests : IocFixture
{
    private sealed class View : IReadOnlyGameItem
    {
        public object GetProperty(string name) => name == "Value" ? 42 : throw new KeyNotFoundException(name);
    }

    [Adapter(typeof(IAdapterTestBase), "Value", typeof(AdapterScopeTests), nameof(ReadValue))]
    public interface IAnnotatedView : IAdapterTestBase;
    public static int ReadValue(IReadOnlyGameItem item) => (int)item.GetProperty("Value");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadOnlyDictionariesRejectWritableRolesBeforeExecution(bool dictionary)
    {
        var data = new Dictionary<string, object> { ["Value"] = 42 };
        var view = new Moq.Mock<IReadOnlyDictionary<string, object>>();
        view.Setup(x => x["Value"]).Returns(42);
        object source = dictionary ? new System.Collections.ObjectModel.ReadOnlyDictionary<string, object>(data) : view.Object;
        var read = new CommandRegistrationDescriptor(typeof(AdapterTestDerivedCommand), typeof(IAdapterTestDerived));
        var write = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        new RegisterIoCDependencyAutoAdapterCommand([]).Register([read, write]);
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Value",
            args => ((IReadOnlyGameItem)args[0]).GetProperty("Value")).Execute();

        Assert.Equal(42, IoC.Resolve<IAdapterTestDerived>(read.AdapterDependencyName, source).Value);
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IMoving>(write.AdapterDependencyName, source));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(write.CommandDependencyName, source));
        var item = Assert.IsAssignableFrom<IGameItem>(CommandRegistrationDescriptor.RequireItem([data]));
        item.SetProperty("Value", 7);
        Assert.Equal(7, data["Value"]);
        Assert.Equal(7, item.GetProperty("Value"));
    }

    [Fact]
    public void ReadOnlySourceSupportsInheritedGettersButRejectsSettersAtCreation()
    {
        var view = new View();
        var read = new CommandRegistrationDescriptor(typeof(AdapterTestDerivedCommand), typeof(IAdapterTestDerived));
        var write = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        new RegisterIoCDependencyAutoAdapterCommand([]).Register([read, write]);
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Value",
            args => ((IReadOnlyGameItem)args[0]).GetProperty("Value")).Execute();

        Assert.Equal(42, IoC.Resolve<IAdapterTestDerived>(read.AdapterDependencyName, view).Value);
        Assert.Equal(42, new DynamicAdapterFactory<IAnnotatedView>().Create(view).Value);
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IMoving>(write.QualifiedAdapterDependencyName, view));
        Assert.Throws<ArgumentException>(() => new DynamicAdapterFactory<AdapterAttributeTests.IAnnotatedMotion>().Create(view));
    }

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