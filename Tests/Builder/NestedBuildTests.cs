using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class NestedBuildTests : IocFixture
{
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

    private sealed class Journal(ITransactionContext inner) : ITransactionContext
    {
        public void OnRollback(Action compensation) => inner.OnRollback(compensation);
    }
}
