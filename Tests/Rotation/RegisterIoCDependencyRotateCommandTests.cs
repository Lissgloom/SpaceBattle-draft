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

        var calls = 0;
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IRotating", _ => ++calls).Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Rotate"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Rotate", (object)null!));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.Rotate", new object(), new object()));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered()
    {
        new RegisterIoCDependencyRotateCommand().Execute();

        Assert.Contains("Adapters.IRotating", Assert.Throws<KeyNotFoundException>(
            () => IoC.Resolve<ICommand>("Commands.Rotate", new object())).Message);
        var error = new InvalidOperationException();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IRotating", _ => throw error).Execute();
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Commands.Rotate", new object())));
    }
}
