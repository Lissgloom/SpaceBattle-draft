using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterDependencyCommandInjectableCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersResolvableCommandInjectableTypes()
    {
        new RegisterDependencyCommandInjectableCommand().Execute();

        var asCommand = IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.CommandInjectable");
        var asInjectable = IoC.Resolve<ICommandInjectable>("Commands.CommandInjectable");
        var asConcrete = IoC.Resolve<CommandInjectableCommand>("Commands.CommandInjectable");

        Assert.IsType<CommandInjectableCommand>(asCommand);
        Assert.IsType<CommandInjectableCommand>(asInjectable);
        Assert.IsType<CommandInjectableCommand>(asConcrete);
    }

    [Fact]
    public void ResolvedStrategy_ReturnsDistinctInstanceEachTime()
    {
        new RegisterDependencyCommandInjectableCommand().Execute();

        var first = IoC.Resolve<CommandInjectableCommand>("Commands.CommandInjectable");
        var second = IoC.Resolve<CommandInjectableCommand>("Commands.CommandInjectable");

        Assert.NotSame(first, second);
        Assert.Contains("Commands.CommandInjectable", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.CommandInjectable", new GameItem())).Message);
        Assert.Contains("Commands.CommandInjectable", Assert.Throws<InvalidOperationException>(new RegisterDependencyCommandInjectableCommand().Execute).Message);
    }
}
