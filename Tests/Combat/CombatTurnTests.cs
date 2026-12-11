using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CombatTurnTests : IocFixture
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void TurnPublishesOnlyAfterEveryStepAndCommitSucceed(bool failAfterStagingOutcome, bool failCommit)
    {
        var original = new GameOverResult(false, null);
        var item = new GameItem(new Dictionary<string, object> { ["health"] = 5, ["active"] = true, ["outcome"] = original });
        var failure = new InvalidOperationException("Publication failed");
        var external = 0;
        var storage = new Moq.Mock<IAtomicGameItem>(Moq.MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(Moq.It.IsAny<string>())).Returns(item.GetProperty);
        storage.Setup(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>())).Callback<IReadOnlyDictionary<string, object>>(changes =>
        {
            Assert.Equal(3, changes.Count);
            Assert.Equal(0, changes["health"]);
            Assert.Equal(false, changes["active"]);
            Assert.Equal(new GameOverResult(true, "remaining"), changes["outcome"]);
            Assert.Equal(1, external);
            if (failCommit) throw failure;
            item.Publish(changes);
        });
        var journal = new TransactionalGameItem(storage.Object);

        void Register(string key, Func<IGameItem, object> factory) =>
            IoC.Resolve<ICommand>("IoC.Register", key, args => factory(Assert.IsAssignableFrom<IGameItem>(Assert.Single(args)))).Execute();

        Register("Adapters.IDamageApplicable", x => new TurnRoles(x, _ => { }));
        Register("Adapters.IEntityDisableContext", x => new TurnRoles(x, _ => { }));
        Register("Adapters.IGameOverCheckable", x => new TurnRoles(x, result =>
        {
            Assert.Equal(0, x.GetProperty("health"));
            Assert.Equal(false, x.GetProperty("active"));
            x.SetProperty("outcome", result);
            Assert.Equal(5, item.GetProperty("health"));
            Assert.Equal(true, item.GetProperty("active"));
            Assert.Same(original, item.GetProperty("outcome"));
            if (failAfterStagingOutcome) throw failure;
        }));

        new RegisterIoCDependencyCombatCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", args => new DisableStep(
            new DisableEntityCommand(IoC.Resolve<IEntityDisableContext>("Adapters.IEntityDisableContext", args)),
            transaction => { transaction.OnRollback(() => external--); external++; })).Execute();
        Assert.Contains("Commands.Combat.Turn", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.Combat.Turn", item)).Message);
        var command = IoC.Resolve<ICommand>("Commands.Combat.Turn", journal);
        if (failAfterStagingOutcome || failCommit)
        {
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(command.Execute));
            Assert.Equal(5, item.GetProperty("health"));
            Assert.Equal(true, item.GetProperty("active"));
            Assert.Same(original, item.GetProperty("outcome"));
            Assert.Equal(0, external);
        }
        else
        {
            command.Execute();
            Assert.Equal(0, item.GetProperty("health"));
            Assert.Equal(false, item.GetProperty("active"));
            Assert.Equal(new GameOverResult(true, "remaining"), item.GetProperty("outcome"));
            Assert.Equal(1, external);
        }
        storage.Verify(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>()), failAfterStagingOutcome ? Moq.Times.Never() : Moq.Times.Once());
    }

    private sealed class DisableStep(ICommand command, Action<ITransactionContext> stage) : ICommand, ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction)
        {
            command.Execute();
            stage(transaction);
        }

        public void Execute() => throw new InvalidOperationException("Expected a shared transaction.");
    }

    private sealed class TurnRoles(IGameItem item, Action<GameOverResult> publish)
        : IDamageApplicable, IEntityDisableContext, IGameOverCheckable
    {
        public int Health { get => (int)item.GetProperty("health"); set => item.SetProperty("health", value); }
        public int Damage => 5;
        public bool IsActive { set => item.SetProperty("active", value); }
        public IEnumerable<string> ActiveTeams => (bool)item.GetProperty("active") ? ["target", "remaining"] : ["remaining"];
        public void Publish(GameOverResult result) => publish(result);
    }
}