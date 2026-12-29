using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class NestedBuildTests : IocFixture
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CaughtPopulateFailureDiscardsOnlyFailedBatch(bool retry)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var old = new GameItem();
        var data = new Dictionary<string, IGameItem> { ["old"] = old };
        var writes = 0;
        var store = new DelegateSessionEntityStore((id, item) => { writes++; data[id] = item; },
            id => data.Remove(id), id => data[id]);
        void Register(string key, Func<object[], object> create) =>
            IoC.Resolve<ICommand>("IoC.Register", key, create).Execute();
        Register("Game.Repository.Create", _ => store);
        Register("Game.Session.CreateCommandQueue", _ => Mock.Of<ICommandContainer>());
        Register("Game.Session.WrapReceiver", _ => Mock.Of<ICommandReceiver>());
        var failure = new Mock<ITransactionalOperation>();
        var error = new InvalidOperationException("abort");
        failure.Setup(x => x.Apply(It.IsAny<ITransactionContext>())).Throws(error);
        const string populate = "Game.Session.Build.PopulateEntities";
        Register("TryPopulate", args => new ActionCommand(() =>
        {
            var stage = IoC.Resolve<ITransactionalOperation>(populate, args);
            var nested = new TransactionalMacroCommand([stage, failure.Object]);
            Assert.Same(error, Assert.Throws<InvalidOperationException>(nested.Execute));
        }));
        var builder = new CommandDrivenGameSessionBuilder().AddStep("Game.Session.Build.InitStorage").AddStep("TryPopulate");
        if (retry) builder.AddStep(populate);
        builder.Build(new("session", [new("new", new Dictionary<string, object>())], new Dictionary<string, string[]>(), 10));
        Assert.Same(old, store.Retrieve("old"));
        if (retry) Assert.NotNull(store.Retrieve("new"));
        else Assert.Throws<KeyNotFoundException>(() => store.Retrieve("new"));
        Assert.Equal(retry ? 1 : 0, writes);
    }

    [Fact]
    public void StoreResolutionCannotRedirectTheContextBeforePublish()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var store = new InMemorySessionEntityStore();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Create", _ => store).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => Mock.Of<ICommandContainer>()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => Mock.Of<ICommandReceiver>()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Redirect", args =>
            IoC.Resolve<ICommand>("IoC.Register", "GameBuilder.Repository", _ =>
            {
                ((IGameSessionContext)args[0]).Repository = new InMemorySessionEntityStore();
                return store;
            })).Execute();
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default").AddStep("Redirect");
        Assert.Throws<InvalidOperationException>(() => builder.Build(new("session",
            [new("entity", new Dictionary<string, object>())], new Dictionary<string, string[]>(), 10)));
        Assert.Throws<KeyNotFoundException>(() => store.Retrieve("entity"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PopulationRequiresInitializedStorage(bool standalone)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var store = new InMemorySessionEntityStore();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Create", _ => store).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => Mock.Of<ICommandContainer>()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => Mock.Of<ICommandReceiver>()).Execute();
        var plan = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        const string populate = "Game.Session.Build.PopulateEntities";
        if (standalone)
        {
            var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", plan);
            var stage = IoC.Resolve<ICommand>(populate, context);
            Assert.Throws<InvalidOperationException>(stage.Execute);
        }
        else
        {
            var builder = new CommandDrivenGameSessionBuilder().AddStep(populate).AddStep("Game.Session.Build.InitStorage");
            Assert.Throws<InvalidOperationException>(() => builder.Build(plan));
        }
        Assert.Throws<KeyNotFoundException>(() => store.Retrieve("entity"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WrappedPopulationWaitsForWholeMacro(bool reject)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var store = new InMemorySessionEntityStore();
        void Register(string key, Func<object[], object> create) =>
            IoC.Resolve<ICommand>("IoC.Register", key, create).Execute();
        Register("Game.Repository.Create", _ => store);
        Register("Game.Session.CreateCommandQueue", _ => Mock.Of<ICommandContainer>());
        Register("Game.Session.WrapReceiver", _ => Mock.Of<ICommandReceiver>());
        var events = new List<string>();
        var error = new InvalidOperationException("rejected");
        Register("Nested", args =>
        {
            var stage = IoC.Resolve<ITransactionalOperation>("Game.Session.Build.PopulateEntities", args);
            var wrapped = new Mock<ICommand>(MockBehavior.Strict);
            wrapped.As<ITransactionalOperation>().Setup(x => x.Apply(It.IsAny<ITransactionContext>()))
                .Callback<ITransactionContext>(transaction =>
                {
                    events.Add("apply");
                    transaction.OnRollback(() => events.Add("undo"));
                    stage.Apply(new Journal(transaction));
                });
            return new MacroCommand([new ActionCommand(() => events.Add("start")), wrapped.Object,
                new ActionCommand(() =>
                {
                    Assert.Throws<KeyNotFoundException>(() => store.Retrieve("entity"));
                    events.Add("end");
                    if (reject) throw error;
                })]);
        });
        var builder = new CommandDrivenGameSessionBuilder().AddStep("Game.Session.Build.InitStorage").AddStep("Nested");
        var blueprint = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        if (reject)
        {
            Assert.Same(error, Assert.Throws<InvalidOperationException>(() => builder.Build(blueprint)));
            Assert.Equal(["start", "apply", "end", "undo"], events);
            Assert.Throws<KeyNotFoundException>(() => store.Retrieve("entity"));
        }
        else
        {
            builder.Build(blueprint);
            Assert.Equal(["start", "apply", "end"], events);
            Assert.NotNull(store.Retrieve("entity"));
        }
    }

    [Fact]
    public void ExternalTransactionCannotPublishThroughDirectWriter()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var old = new GameItem();
        var data = new Dictionary<string, IGameItem> { ["old"] = old };
        var writes = 0;
        var store = new DelegateSessionEntityStore((id, item) => { writes++; data[id] = item; },
            id => data.Remove(id), id => data[id]);
        var blueprint = new GameSessionBlueprint("session", [new("entity", new Dictionary<string, object>())],
            new Dictionary<string, string[]>(), 10);
        var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        context.Repository = store;
        var stage = IoC.Resolve<ITransactionalOperation>("Game.Session.Build.PopulateEntities", context);
        var failure = new Mock<ITransactionalOperation>();
        failure.Setup(x => x.Apply(It.IsAny<ITransactionContext>())).Throws(new InvalidOperationException("last"));
        Assert.Throws<InvalidOperationException>(() => new TransactionalMacroCommand([stage, failure.Object]).Execute());
        Assert.Throws<KeyNotFoundException>(() => store.Retrieve("entity"));
        Assert.Same(old, store.Retrieve("old"));
        Assert.Equal(0, writes);
        failure.Verify(x => x.Apply(It.IsAny<ITransactionContext>()), Times.Never);
        ((ICommand)stage).Execute();
        Assert.NotNull(store.Retrieve("entity"));
        Assert.Equal(1, writes);

        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Create", _ => store).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => Mock.Of<ICommandContainer>()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => Mock.Of<ICommandReceiver>()).Execute();
        var first = store.Retrieve("entity");
        IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default").Build(blueprint);
        Assert.Equal(2, writes);
        Assert.NotSame(first, store.Retrieve("entity"));
        Assert.Same(old, store.Retrieve("old"));
    }

    private sealed class Journal(ITransactionContext inner) : ITransactionContext
    {
        public void OnRollback(Action compensation) => inner.OnRollback(compensation);
    }
}
