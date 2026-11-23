using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyRotateCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersCommandsRotateDependency()
    {
        var item = new Mock<IGameItem>().Object;
        var rotatingAdapterMock = new Mock<IRotating>();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Adapters.IRotating",
            (object[] _) => rotatingAdapterMock.Object).Execute();

        new RegisterIoCDependencyRotateCommand().Execute();

        var rotateCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Rotate", item);

        Assert.IsType<RotateCommand>(rotateCmd);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull()
    {
        new RegisterIoCDependencyRotateCommand().Execute();

        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Rotate"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Rotate", (object)null!));
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered()
    {
        new RegisterIoCDependencyRotateCommand().Execute();

        Assert.ThrowsAny<Exception>(
            () => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Rotate", new Mock<IGameItem>().Object));
    }
}
