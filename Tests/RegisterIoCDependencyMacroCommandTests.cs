using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyMacroCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersCommandsMacroDependency()
    {
        new RegisterIoCDependencyMacroCommand(Ioc).Execute();

        var mockCmd1 = new Mock<SpaceBattle.Lib.ICommand>();
        var mockCmd2 = new Mock<SpaceBattle.Lib.ICommand>();
        var commands = new[] { mockCmd1.Object, mockCmd2.Object };

        var macroCmd = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Macro", commands);

        Assert.IsType<MacroCommand>(macroCmd);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrWrongType()
    {
        new RegisterIoCDependencyMacroCommand(Ioc).Execute();

        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Macro"));
        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Macro", "not-commands"));
    }
}
