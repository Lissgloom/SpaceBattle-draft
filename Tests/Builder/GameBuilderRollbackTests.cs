using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class GameBuilderRollbackTests : IocFixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExternalStoreAndContextRecoverFromPartialSave(bool fail)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var createContext = new Mock<IGameSessionContext>();
        createContext.SetupAllProperties();
        var blueprint = new GameSessionBlueprint("session", [new("existing", new Dictionary<string, object>()),
            new("new", new Dictionary<string, object>())], new Dictionary<string, string[]>(), 10);
        createContext.SetupGet(c => c.Blueprint).Returns(blueprint);
        var previous = new GameItem();
        var external = new Dictionary<string, IGameItem> { ["existing"] = previous };
        Register("Game.Session.Context.Create", _ => createContext.Object);
        Register("Game.Session.CreateCommandQueue", _ => new Mock<ICommandContainer>().Object);
        Register("Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object);
        Register("Game.Repository.Create", _ => new DelegateSessionEntityStore((id, item) =>
        {
            external[id] = item;
            if (fail && id == "new") throw new InvalidOperationException("External save failed after mutation.");
        }, id =>
        {
            Assert.NotSame(parent, IoC.Resolve<Scope>("Scopes.Current"));
            external.Remove(id);
        }, id => external[id]));
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        if (fail)
        {
            Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint));
            Assert.Same(previous, Assert.Single(external).Value);
            Assert.Null(createContext.Object.Scope);
            Assert.Null(createContext.Object.Repository);
            Assert.Null(createContext.Object.CommandQueue);
        }
        else
        {
            var session = builder.Build(blueprint);
            Assert.Same(external["new"], session.Repository.Retrieve("new"));
            Assert.NotSame(previous, external["existing"]);
        }
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ISessionEntityStore>("GameBuilder.Repository"));
    }

    [Fact]
    public void StandalonePopulationUsesTransactionAndDelegatesAreRequired()
    {
        var target = new Mock<ISessionEntitiesBuildable>();
        new PopulateSessionEntitiesBuildCommand(target.Object).Execute();
        target.Verify(x => x.PopulateEntities(It.IsAny<ITransactionContext>()), Times.Once);
        Assert.Throws<ArgumentNullException>(() => new DelegateSessionEntityStore(null!, _ => { }, _ => new GameItem()));
        Assert.Throws<ArgumentNullException>(() => new DelegateSessionEntityStore((_, _) => { }, null!, _ => new GameItem()));
        Assert.Throws<ArgumentNullException>(() => new DelegateSessionEntityStore((_, _) => { }, _ => { }, null!));
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}