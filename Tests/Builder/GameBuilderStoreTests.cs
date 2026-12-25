using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class GameBuilderStoreTests : IocFixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedSecondWriteUndoesNewAndOverwrittenKeys(bool rollbackFails)
    {
        var previous = new GameItem();
        var update = new GameItem();
        var external = new Dictionary<string, IGameItem> { ["existing"] = previous };
        var primary = new InvalidOperationException("write failed");
        var rollback = new InvalidOperationException("restore failed");
        var store = new DelegateSessionEntityStore((id, item) =>
        {
            external[id] = item;
            if (id == "existing" && ReferenceEquals(item, update)) throw primary;
            if (rollbackFails && ReferenceEquals(item, previous)) throw rollback;
        }, id => external.Remove(id), id => external[id]);
        void Publish() => store.SaveBatch([new("new", update), new("existing", update)]);
        if (rollbackFails)
        {
            var errors = Assert.Throws<AggregateException>(Publish).InnerExceptions;
            Assert.Collection(errors, e => Assert.Same(primary, e), e => Assert.Same(rollback, e));
        }
        else Assert.Same(primary, Assert.Throws<InvalidOperationException>(Publish));
        Assert.Same(previous, store.Retrieve("existing"));
        Assert.Throws<KeyNotFoundException>(() => store.Retrieve("new"));
    }

    [Fact]
    public void InvalidSecondEntryDoesNotPublishFirstEntry()
    {
        var store = new InMemorySessionEntityStore();
        var item = new GameItem();
        KeyValuePair<string, IGameItem> first = new("first", item);
        Assert.Throws<ArgumentNullException>(() => store.SaveBatch(null!));
        Assert.Throws<ArgumentException>(() => store.SaveBatch([first, first]));
        Assert.Throws<ArgumentException>(() => store.SaveBatch([first, new(" ", item)]));
        Assert.Throws<ArgumentNullException>(() => store.SaveBatch([first, new("second", null!)]));
        Assert.Throws<KeyNotFoundException>(() => store.Retrieve("first"));
        Assert.Throws<KeyNotFoundException>(() => store.Retrieve("second"));
    }

    [Fact]
    public void ABuildRejectsMultipleStoresBeforePublishingAnyBatch()
    {
        var first = new InMemorySessionEntityStore();
        var second = new InMemorySessionEntityStore();
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        Register("Game.Repository.Create", _ => first);
        Register("Game.Session.CreateCommandQueue", _ => new Moq.Mock<ICommandContainer>().Object);
        Register("Game.Session.WrapReceiver", _ => new Moq.Mock<ICommandReceiver>().Object);
        Register("SwitchStore", args => new ActionCommand(() => ((IGameSessionContext)args[0]).Repository = second));
        var blueprint = new GameSessionBlueprint("session", [new("a", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default")
            .AddStep("Game.Session.Build.PopulateEntities").AddStep("SwitchStore").AddStep("Game.Session.Build.PopulateEntities");
        Assert.Contains("multiple entity stores", Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint)).Message);
        Assert.Throws<KeyNotFoundException>(() => first.Retrieve("a"));
        Assert.Throws<KeyNotFoundException>(() => second.Retrieve("a"));
        new CommandDrivenGameSessionBuilder().AddStep("Game.Session.Build.InitStorage").Build(blueprint);

        static void Register(string key, Func<object[], object> factory) =>
            IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
    }

    [Fact]
    public void RemoveDeletesOnlySelectedEntityAndMissingIdIsNoOp()
    {
        var repository = new InMemorySessionEntityStore();
        var retained = new GameItem();
        repository.Save("remove", new GameItem());
        repository.Save("retain", retained);
        repository.Remove("remove");
        repository.Remove("missing");
        Assert.Throws<KeyNotFoundException>(() => repository.Retrieve("remove"));
        Assert.Same(retained, repository.Retrieve("retain"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void RemoveRejectsInvalidIdWithoutChangingRepository(string id)
    {
        var repository = new InMemorySessionEntityStore();
        var item = new GameItem();
        repository.Save("id", item);
        Assert.Throws<ArgumentException>(() => repository.Remove(id));
        Assert.Same(item, repository.Retrieve("id"));
    }
}