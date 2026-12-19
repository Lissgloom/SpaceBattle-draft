using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyMacroCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersCommandsMacroDependency()
    {
        new RegisterIoCDependencyMacroCommand().Execute();

        var mockCmd1 = new Mock<SpaceBattle.Lib.ICommand>();
        var mockCmd2 = new Mock<SpaceBattle.Lib.ICommand>();
        var commands = new[] { mockCmd1.Object, mockCmd2.Object };

        var macroCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Macro", commands);

        Assert.IsType<MacroCommand>(macroCmd);
    }

    [Fact]
    public void TransactionalMacroReportsItsKeyForInvalidArguments()
    {
        new RegisterIoCDependencyTransactionalMacroCommand().Execute();
        var error = Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.TransactionalMacro", "invalid"));
        Assert.Contains("Commands.TransactionalMacro", error.Message);
        Assert.Equal("args", error.ParamName);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrWrongType()
    {
        new RegisterIoCDependencyMacroCommand().Execute();

        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Macro"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Macro", "not-commands"));
    }
}
