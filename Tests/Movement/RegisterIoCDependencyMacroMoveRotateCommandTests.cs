using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyMacroMoveRotateCommandTests : IocFixture
{
    public RegisterIoCDependencyMacroMoveRotateCommandTests()
    {
        new RegisterIoCDependencyMacroCommand().Execute();
    }

    [Fact]
    public void MacroMove_ResolvesAndExecutesConfiguredCommands()
    {
        var item = new Mock<IGameItem>().Object;
        var moveCmdMock = new Mock<SpaceBattle.Lib.ICommand>();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Specs.Move",
            (object[] _) => new[] { "Commands.Move" }).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.Move",
            (object[] _) => moveCmdMock.Object).Execute();

        new RegisterIoCDependencyMacroMoveRotateCommand().Execute();

        var macro = IoC.Resolve<SpaceBattle.Lib.ICommand>("Macro.Move", item);
        macro.Execute();

        Assert.IsType<MacroCommand>(macro);
        moveCmdMock.Verify(m => m.Execute(), Times.Once());
    }

    [Fact]
    public void MacroRotate_ResolvesAndExecutesConfiguredCommands()
    {
        var item = new Mock<IGameItem>().Object;
        var rotateCmdMock = new Mock<SpaceBattle.Lib.ICommand>();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Specs.Rotate",
            (object[] _) => new[] { "Commands.Rotate" }).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.Rotate",
            (object[] _) => rotateCmdMock.Object).Execute();

        new RegisterIoCDependencyMacroMoveRotateCommand().Execute();

        var macro = IoC.Resolve<SpaceBattle.Lib.ICommand>("Macro.Rotate", item);
        macro.Execute();

        Assert.IsType<MacroCommand>(macro);
        rotateCmdMock.Verify(m => m.Execute(), Times.Once());
    }

    [Fact]
    public void MacroMove_ShouldThrow_WhenSpecNotRegistered()
    {
        new RegisterIoCDependencyMacroMoveRotateCommand().Execute();

        Assert.ThrowsAny<Exception>(
            () => IoC.Resolve<SpaceBattle.Lib.ICommand>("Macro.Move", new Mock<IGameItem>().Object));
    }
}
