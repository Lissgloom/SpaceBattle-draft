using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CommandDrivenGameSessionBuilderTests : IocFixture
{
    public CommandDrivenGameSessionBuilderTests()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
    }

    [Fact]
    public void Build_CreatesIsolatedScopeRepositoryAndPopulatesEntities()
    {
        var queueMock = new Mock<ICommandContainer>().Object;
        var receiverMock = new Mock<ICommandReceiver>().Object;

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Game.Session.CreateCommandQueue",
            (object[] _) => queueMock).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Game.Session.WrapReceiver",
            (object[] _) => receiverMock).Execute();

        var blueprint = new GameSessionBlueprint(
            SessionId: "match-42",
            Entities:
            [
                new GameEntityBlueprint("ship-1", new Dictionary<string, object>
                {
                    ["Position"] = new Point(0, 0),
                    ["ScalarVelocity"] = 5
                }),
                new GameEntityBlueprint("asteroid-1", new Dictionary<string, object>
                {
                    ["Position"] = new Point(10, 10)
                })
            ],
            MacroSpecs: new Dictionary<string, string[]>
            {
                ["Specs.MoveWithFuel"] = ["Commands.CheckFuel", "Commands.BurnFuel", "Commands.Move"]
            },
            FrameLimit: 16);

        var outerScope = IoC.Resolve<object>("Scopes.Current");
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        var session = builder.Build(blueprint);

        Assert.Same(outerScope, IoC.Resolve<object>("Scopes.Current"));
        Assert.NotSame(outerScope, session.Scope);
        Assert.Same(queueMock, session.CommandQueue);

        var ship = session.Repository.Retrieve("ship-1");
        Assert.Equal(new Point(0, 0), ship.GetProperty("Position"));
        Assert.Equal(5, ship.GetProperty("ScalarVelocity"));

        new InSeparateScopeCommand(
            new AssertInScopeCommand(() =>
            {
                Assert.Equal("match-42", IoC.Resolve<string>("Game.Session.Id"));
                Assert.Equal(16, IoC.Resolve<int>("Engine.Loop.FrameLimit"));
                Assert.Same(ship, IoC.Resolve<IGameItem>("GameBuilder.Entity.Get", "ship-1"));
                Assert.Equal(
                    ["Commands.CheckFuel", "Commands.BurnFuel", "Commands.Move"],
                    IoC.Resolve<string[]>("Specs.MoveWithFuel"));
            }),
            session.Scope).Execute();
    }

    [Fact]
    public void Build_ThrowsInvalidOperationException_WhenEntityIdsDuplicate()
    {
        var queueMock = new Mock<ICommandContainer>().Object;
        var receiverMock = new Mock<ICommandReceiver>().Object;

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", (object[] _) => queueMock).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Game.Session.WrapReceiver", (object[] _) => receiverMock).Execute();

        var blueprint = new GameSessionBlueprint(
            SessionId: "match-dup",
            Entities:
            [
                new GameEntityBlueprint("dup-id", new Dictionary<string, object>()),
                new GameEntityBlueprint("dup-id", new Dictionary<string, object>())
            ],
            MacroSpecs: new Dictionary<string, string[]>(),
            FrameLimit: 10);

        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");

        Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint));
    }

    [Fact]
    public void Build_ThrowsArgumentNullException_WhenBlueprintIsNull()
    {
        var builder = new CommandDrivenGameSessionBuilder();
        Assert.Throws<ArgumentNullException>(() => builder.Build(null!));
    }

    private sealed class AssertInScopeCommand(Action assertion) : SpaceBattle.Lib.ICommand
    {
        public void Execute() => assertion();
    }
}
