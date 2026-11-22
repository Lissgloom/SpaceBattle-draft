using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyActionsStartCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersActionsStartDependency()
    {
        var startable = new Mock<IStartable>().Object;
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Adapters.IStartable",
            (object[] _) => startable).Execute();

        new RegisterIoCDependencyActionsStartCommand(Ioc).Execute();

        var result = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start", new Mock<IGameItem>().Object);

        Assert.IsType<StartCommand>(result);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull()
    {
        new RegisterIoCDependencyActionsStartCommand(Ioc).Execute();

        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start"));
        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start", (object)null!));
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered()
    {
        new RegisterIoCDependencyActionsStartCommand(Ioc).Execute();

        Assert.ThrowsAny<Exception>(
            () => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start", new Mock<IGameItem>().Object));
    }
}
