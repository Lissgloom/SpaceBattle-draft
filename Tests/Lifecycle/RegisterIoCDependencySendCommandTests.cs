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
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Adapters.IStartable",
            (object[] _) => startable).Execute();

        new RegisterIoCDependencyActionsStartCommand().Execute();

        var result = IoC.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start", new Mock<IGameItem>().Object);

        Assert.IsType<StartCommand>(result);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull()
    {
        new RegisterIoCDependencyActionsStartCommand().Execute();

        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start", (object)null!));
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered()
    {
        new RegisterIoCDependencyActionsStartCommand().Execute();

        Assert.Contains("Adapters.IStartable", Assert.Throws<KeyNotFoundException>(
            () => IoC.Resolve<SpaceBattle.Lib.ICommand>("Actions.Start", new Mock<IGameItem>().Object)).Message);
    }
}
