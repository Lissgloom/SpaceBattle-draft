using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class GameBuilderRollbackTests : IocFixture
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StoreMustMatchBothResultAndScope(bool reinitialize)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var first = new InMemorySessionEntityStore();
        var second = new InMemorySessionEntityStore();
        var stores = new Queue<ISessionEntityStore>([first, second]);
        Register("Game.Repository.Create", _ => stores.Dequeue());
        Register("Game.Session.CreateCommandQueue", _ => new Mock<ICommandContainer>().Object);
        Register("Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object);
        Register("ReplaceRegistration", _ => new ActionCommand(() => Register("GameBuilder.Repository", _ => second)));
        var plan = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        IGameSessionBuilder Default() => IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        var invalid = Default().AddStep(reinitialize ? "Game.Session.Build.InitStorage" : "ReplaceRegistration");
        Assert.Throws<InvalidOperationException>(() => invalid.Build(plan));
        Assert.Throws<KeyNotFoundException>(() => first.Retrieve("entity"));
        Assert.Throws<KeyNotFoundException>(() => second.Retrieve("entity"));

        Register("Game.Repository.Create", _ => first);
        var result = Default().Build(plan);
        Assert.Same(first, result.Repository);
        new InSeparateScopeCommand(new ActionCommand(() =>
            Assert.Same(result.Repository.Retrieve("entity"), IoC.Resolve<IGameItem>("GameBuilder.Entity.Get", "entity"))),
            result.Scope).Execute();
    }

    [Fact]
    public void ScopeStageFailureRestoresContextBeforeAnyStorePublication()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var priorScope = IoC.Resolve<Scope>("Scopes.New");
        var priorStore = new Mock<ISessionEntityStore>(MockBehavior.Strict);
        var priorQueue = new Mock<ICommandContainer>().Object;
        var external = new Mock<ISessionEntityStore>(MockBehavior.Strict);
        var blueprint = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        context.Scope = priorScope;
        context.Repository = priorStore.Object;
        context.CommandQueue = priorQueue;
        var error = new InvalidOperationException("Scope allocation failed.");
        var stage = new Mock<ISessionScopeBuildable>(MockBehavior.Strict);
        stage.SetupGet(x => x.CreateScope).Returns((Action)(() =>
        {
            Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
            context.Scope = IoC.Resolve<Scope>("Scopes.New");
            context.Repository = external.Object;
            context.CommandQueue = new Mock<ICommandContainer>().Object;
            throw error;
        }));
        Register("Game.Session.Context.Create", _ => context);
        Register("Game.Session.Scope.Create", _ => new CreateSessionScopeBuildCommand(stage.Object));
        var repositoryRequests = 0;
        Register("Game.Repository.Create", _ => { repositoryRequests++; return external.Object; });

        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint)));
        stage.VerifyGet(x => x.CreateScope, Times.Once);
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Same(priorScope, context.Scope);
        Assert.Same(priorStore.Object, context.Repository);
        Assert.Same(priorQueue, context.CommandQueue);
        Assert.Equal(0, repositoryRequests);
        priorStore.VerifyNoOtherCalls();
        external.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExternalStorePublishesBothEntitiesOrNeitherWhileAReaderRaces(bool fail)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var createContext = new Mock<IGameSessionContext>();
        createContext.SetupAllProperties();
        var blueprint = new GameSessionBlueprint("session", [new("existing", new Dictionary<string, object>()),
            new("new", new Dictionary<string, object>())], new Dictionary<string, string[]>(), 10);
        createContext.SetupGet(c => c.Blueprint).Returns(blueprint);
        var previous = new GameItem();
        var external = new InMemorySessionEntityStore();
        external.Save("existing", previous);
        Register("Game.Session.Context.Create", _ => createContext.Object);
        Register("Game.Session.CreateCommandQueue", _ => new Mock<ICommandContainer>().Object);
        Register("Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object);
        var primary = new InvalidOperationException("Second entity rejected.");
        using var preparing = new ManualResetEventSlim();
        using var observed = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(10);
        var store = new DelegateSessionEntityStore((id, item) =>
        {
            external.Save(id, item);
            if (id == "new")
            {
                preparing.Set();
                Assert.True(observed.Wait(timeout));
                if (fail) throw primary;
            }
        }, external.Remove, external.Retrieve);
        Register("Game.Repository.Create", _ => store);
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        var reader = Task.Run(() =>
        {
            Assert.True(preparing.Wait(timeout));
            observed.Set();
            if (fail)
            {
                Assert.Same(previous, store.Retrieve("existing"));
                Assert.Throws<KeyNotFoundException>(() => store.Retrieve("new"));
            }
            else Assert.NotSame(previous, store.Retrieve("existing"));
        });
        if (fail)
        {
            Assert.Same(primary, Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint)));
            Assert.Same(previous, store.Retrieve("existing"));
            Assert.Throws<KeyNotFoundException>(() => store.Retrieve("new"));
            Assert.Null(createContext.Object.Scope);
            Assert.Null(createContext.Object.Repository);
            Assert.Null(createContext.Object.CommandQueue);
        }
        else
        {
            var session = builder.Build(blueprint);
            Assert.Same(external.Retrieve("new"), session.Repository.Retrieve("new"));
            Assert.NotSame(previous, external.Retrieve("existing"));
        }
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ISessionEntityStore>("GameBuilder.Repository"));
        await reader.WaitAsync(timeout);
    }

    [Fact]
    public void LaterOrdinaryStageCannotObserveOrPublishStagedEntities()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var blueprint = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        var priorScope = new Scope();
        var priorStore = new InMemorySessionEntityStore();
        var priorQueue = new Mock<ICommandContainer>().Object;
        var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        context.Scope = priorScope;
        context.Repository = priorStore;
        context.CommandQueue = priorQueue;
        var store = new Mock<ISessionEntityStore>(MockBehavior.Strict);
        var failure = new InvalidOperationException("Late stage failed.");
        Register("Game.Session.Context.Create", _ => context);
        Register("Game.Session.CreateCommandQueue", _ => new Mock<ICommandContainer>().Object);
        Register("Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object);
        Register("Game.Repository.Create", _ => store.Object);
        var effects = new List<string>();
        Register("Test.CompensableStage", _ => new CompensableStage(effects));
        Register("Test.LateStage", _ => new ActionCommand(() =>
        {
            Assert.NotSame(parent, IoC.Resolve<Scope>("Scopes.Current"));
            store.VerifyNoOtherCalls();
            throw failure;
        }));
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default")
            .AddStep("Test.CompensableStage").AddStep("Test.LateStage");
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint)));
        Assert.Equal(["applied", "compensated"], effects);
        store.VerifyNoOtherCalls();
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Same(priorScope, context.Scope);
        Assert.Same(priorStore, context.Repository);
        Assert.Same(priorQueue, context.CommandQueue);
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
        var store = new DelegateSessionEntityStore((_, _) => { }, _ => { }, _ => new GameItem());
        store.Save("id", new GameItem());
        store.Remove("id");
    }

    [Fact]
    public void StandalonePopulationPublishesToTheConfiguredStore()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var blueprint = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        context.Repository = new InMemorySessionEntityStore();
        new PopulateSessionEntitiesBuildCommand(new SessionEntitiesStageFactory(context)).Execute();
        Assert.NotNull(context.Repository.Retrieve("entity"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NativeBatchPublishesOneSnapshotOrKeepsTheOriginal(bool fail)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        Register("Game.Session.CreateCommandQueue", _ => new Mock<ICommandContainer>().Object);
        Register("Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object);
        var plan = new GameSessionBlueprint("session", [new("existing", new Dictionary<string, object>()),
            new("new", new Dictionary<string, object>())], new Dictionary<string, string[]>(), 10);
        var timeout = TimeSpan.FromSeconds(10);
        using var staged = new ManualResetEventSlim();
        using var observed = new ManualResetEventSlim();
        var failure = new InvalidOperationException("Batch rejected.");
        var external = new SnapshotStore(id =>
        {
            if (id == "existing")
            {
                staged.Set();
                Assert.True(observed.Wait(timeout));
            }
            else if (fail) throw failure;
        });
        var before = external.Snapshot;
        Register("Game.Repository.Create", _ => external);
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        var reader = Task.Run(() =>
        {
            Assert.True(staged.Wait(timeout));
            var snapshot = external.Snapshot;
            observed.Set();
            return snapshot;
        });

        if (fail)
        {
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => builder.Build(plan)));
            Assert.Same(before, external.Snapshot);
        }
        else
        {
            var session = builder.Build(plan);
            Assert.NotSame(before["existing"], external.Retrieve("existing"));
            Assert.Same(external.Snapshot["new"], session.Repository.Retrieve("new"));
            Assert.Same(before["other"], external.Retrieve("other"));
        }
        Assert.Same(before, await reader.WaitAsync(timeout));
    }

    private sealed class SnapshotStore(Action<string> afterStage) : ISessionEntityStore
    {
        private readonly object _writer = new();
        private volatile IReadOnlyDictionary<string, IGameItem> _published =
            new Dictionary<string, IGameItem> { ["existing"] = new GameItem(), ["other"] = new GameItem() };

        public IReadOnlyDictionary<string, IGameItem> Snapshot => _published;
        public IGameItem Retrieve(string entityId) => Snapshot[entityId];
        public void Save(string entityId, IGameItem entity) => throw new NotSupportedException();
        public void Remove(string entityId) => throw new NotSupportedException();

        public void SaveBatch(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
        {
            lock (_writer)
            {
                var next = new Dictionary<string, IGameItem>(_published);
                foreach (var (id, item) in entities)
                {
                    next[id] = item;
                    afterStage(id);
                }
                _published = next;
            }
        }
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();

    private sealed class CompensableStage(List<string> effects) : ICommand, ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction)
        {
            transaction.OnRollback(() => effects.Add("compensated"));
            effects.Add("applied");
        }

        public void Execute() => throw new InvalidOperationException("Expected the builder transaction.");
    }
}