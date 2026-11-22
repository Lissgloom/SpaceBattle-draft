using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterDependencyCommandInjectableCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersResolvableCommandInjectableTypes()
    {
        new RegisterDependencyCommandInjectableCommand(Ioc).Execute();

        var asCommand = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.CommandInjectable");
        var asInjectable = Ioc.Resolve<ICommandInjectable>("Commands.CommandInjectable");
        var asConcrete = Ioc.Resolve<CommandInjectableCommand>("Commands.CommandInjectable");

        Assert.IsType<CommandInjectableCommand>(asCommand);
        Assert.IsType<CommandInjectableCommand>(asInjectable);
        Assert.IsType<CommandInjectableCommand>(asConcrete);
    }

    [Fact]
    public void ResolvedStrategy_ReturnsDistinctInstanceEachTime()
    {
        new RegisterDependencyCommandInjectableCommand(Ioc).Execute();

        var first = Ioc.Resolve<CommandInjectableCommand>("Commands.CommandInjectable");
        var second = Ioc.Resolve<CommandInjectableCommand>("Commands.CommandInjectable");

        Assert.NotSame(first, second);
    }
}
