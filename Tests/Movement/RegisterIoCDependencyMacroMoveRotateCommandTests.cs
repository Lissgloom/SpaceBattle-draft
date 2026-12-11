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

        Assert.Contains("Specs.Move", Assert.Throws<KeyNotFoundException>(
            () => IoC.Resolve<ICommand>("Macro.Move", new object())).Message);
    }

    [Theory]
    [InlineData(false, "Specs.Move -> Specs.Move")]
    [InlineData(true, "Specs.Move -> Specs.Rotate -> Specs.Move")]
    public void RecursiveSpecsAreRejectedAndRepeatedLeafStillWorks(bool mutual, string path)
    {
        new RegisterIoCDependencyMacroMoveRotateCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Specs.Move", _ => new[] { mutual ? "Macro.Rotate" : "Macro.Move" }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Specs.Rotate", _ => new[] { "Macro.Move" }).Execute();
        var target = new object();
        Assert.Contains(path, Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Macro.Move", target)).Message);

        var leaf = new Mock<ICommand>();
        IoC.Resolve<ICommand>("IoC.Register", "Specs.Move", _ => new[] { "Commands.Move", "Commands.Move" }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.Move", args =>
        {
            Assert.Same(target, Assert.Single(args));
            return leaf.Object;
        }).Execute();
        IoC.Resolve<ICommand>("Macro.Move", target).Execute();
        leaf.Verify(command => command.Execute(), Times.Exactly(2));
    }
}
