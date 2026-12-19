using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyMoveCommandTests : IocFixture
{
    [Fact]
    public void Execute_RegistersCommandsMoveDependency()
    {
        var item = new Mock<IGameItem>().Object;
        var mockMoving = new Mock<IMoving>();
        mockMoving.SetupProperty(m => m.Position, new Point(1, 2));
        mockMoving.SetupGet(m => m.Velocity).Returns(new Vector(3, 4));

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Adapters.IMoving",
            (object[] _) => mockMoving.Object).Execute();

        new RegisterIoCDependencyMoveCommand().Execute();

        var moveCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move", item);

        Assert.IsType<MoveCommand>(moveCmd);
        moveCmd.Execute();
        Assert.Equal(new Point(4, 6), mockMoving.Object.Position);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull()
    {
        new RegisterIoCDependencyMoveCommand().Execute();

        var calls = 0;
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IMoving", _ => ++calls).Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move", (object)null!));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.Move", new object(), new object()));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered()
    {
        new RegisterIoCDependencyMoveCommand().Execute();

        Assert.Contains("Adapters.IMoving", Assert.Throws<KeyNotFoundException>(
            () => IoC.Resolve<ICommand>("Commands.Move", new object())).Message);
        var error = new InvalidOperationException();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IMoving", _ => throw error).Execute();
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Commands.Move", new object())));
    }
}
