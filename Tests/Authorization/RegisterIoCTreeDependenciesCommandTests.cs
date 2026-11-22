using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCTreeDependenciesCommandTests : IocFixture
{
    private readonly Dictionary<(string, string), CollisionTree> _storage = new();

    public RegisterIoCTreeDependenciesCommandTests()
    {
        new RegisterIoCDependencyMacroCommand(Ioc).Execute();
        new RegisterIoCTreeDependenciesCommand(_storage, Ioc).Execute();
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenStorageIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCTreeDependenciesCommand(null!, Ioc));
    }

    [Fact]
    public void Execute_RegistersAllCollisionDependenciesAndMacro()
    {
        var item = new Mock<IGameItem>().Object;
        var moveMock = new Mock<SpaceBattle.Lib.ICommand>();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Adapters.ICollisionTreeCreatable",
            (object[] _) => new Mock<ICollisionTreeCreatable>().Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Adapters.ICollisionFileReadable",
            (object[] _) => new Mock<ICollisionFileReadable>().Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Adapters.ICollisionInfoCreatable",
            (object[] _) => new Mock<ICollisionInfoCreatable>().Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Adapters.ICollisionFileWritable",
            (object[] _) => new Mock<ICollisionFileWritable>().Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Adapters.ICollisionStorageEntry",
            (object[] _) => new Mock<ICollisionStorageEntry>().Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Adapters.ICollisionCheckable",
            (object[] _) => new Mock<ICollisionCheckable>().Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Commands.Move",
            (object[] _) => moveMock.Object).Execute();

        Assert.Same(_storage, Ioc.Resolve<IDictionary<(string, string), CollisionTree>>("Collision.Storage"));
        Assert.IsType<CreateCollisionTreeCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionTree.Create", item));
        Assert.IsType<ReadCollisionInfoFileCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionTree.ReadFile", item));
        Assert.IsType<CreateCollisionInfoCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionInfo.Create", item));
        Assert.IsType<WriteCollisionInfoFileCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionInfo.WriteFile", item));
        Assert.IsType<AddToStorageCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("Collision.Tree.Add", item));
        Assert.IsType<CheckCollisionsCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("Commands.CheckCollisions", item));
        Assert.IsType<MacroCommand>(Ioc.Resolve<SpaceBattle.Lib.ICommand>("Macro.MoveWithCollisionCheck", item));
    }

    [Fact]
    public void ResolvedStrategies_ShouldThrow_WhenArgsMissingOrAdapterNotRegistered()
    {
        var item = new Mock<IGameItem>().Object;

        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionTree.Create"));
        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionTree.ReadFile"));
        Assert.ThrowsAny<Exception>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("CollisionTree.Create", item));
        Assert.ThrowsAny<Exception>(() => Ioc.Resolve<object>("NonExistentKey"));
    }
}
