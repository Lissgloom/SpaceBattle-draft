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

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Adapters.IMoving",
            (object[] _) => mockMoving.Object).Execute();

        new RegisterIoCDependencyMoveCommand(Ioc).Execute();

        var moveCmd = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move", item);

        Assert.IsType<MoveCommand>(moveCmd);
        moveCmd.Execute();
        Assert.Equal(new Point(4, 6), mockMoving.Object.Position);
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull()
    {
        new RegisterIoCDependencyMoveCommand(Ioc).Execute();

        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move"));
        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move", (object)null!));
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered()
    {
        new RegisterIoCDependencyMoveCommand(Ioc).Execute();

        Assert.ThrowsAny<Exception>(
            () => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.Move", new Mock<IGameItem>().Object));
    }
}
