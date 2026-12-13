using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CombatTurnTests : IocFixture
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void TurnNotifiesOnlyAfterEveryStepAndCommitSucceed(bool failAfterStagingOutcome, bool failCommit)
    {
        var original = new GameOverResult(false, null);
        var item = new GameItem(new Dictionary<string, object> { ["health"] = 5, ["active"] = true, ["outcome"] = original });
        var failure = new InvalidOperationException("Publication failed");
        var compensated = 0;
        var notifications = new List<GameOverResult>();
        var observer = new Observer(result =>
        {
            Assert.Equal(0, item.GetProperty("health"));
            Assert.Equal(false, item.GetProperty("active"));
            Assert.Same(result, item.GetProperty(GameOverResult.PropertyName));
            notifications.Add(result);
        });
        var storage = new Moq.Mock<IAtomicGameItem>(Moq.MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(Moq.It.IsAny<string>())).Returns(item.GetProperty);
        storage.Setup(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>())).Callback<IReadOnlyDictionary<string, object>>(changes =>
        {
            Assert.Equal(3, changes.Count);
            Assert.Equal(0, changes["health"]);
            Assert.Equal(false, changes["active"]);
            Assert.Equal(new GameOverResult(true, "remaining"), changes["outcome"]);
            Assert.Equal(1, compensated);
            Assert.Empty(notifications);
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
            x.SetProperty(GameOverResult.PropertyName, result);
            Assert.Equal(5, item.GetProperty("health"));
            Assert.Equal(true, item.GetProperty("active"));
            Assert.Same(original, item.GetProperty("outcome"));
            if (failAfterStagingOutcome) throw failure;
        }));

        new RegisterIoCDependencyCombatCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", args => new DisableStep(
            new DisableEntityCommand(IoC.Resolve<IEntityDisableContext>("Adapters.IEntityDisableContext", args)),
            transaction => { transaction.OnRollback(() => compensated--); compensated++; })).Execute();
        Assert.Contains("Commands.Combat.Turn", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.Combat.Turn", item)).Message);
        var command = IoC.Resolve<ICommand>("Commands.Combat.Turn", journal, observer);
        if (failAfterStagingOutcome || failCommit)
        {
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(command.Execute));
            Assert.Equal(5, item.GetProperty("health"));
            Assert.Equal(true, item.GetProperty("active"));
            Assert.Same(original, item.GetProperty("outcome"));
            Assert.Equal(0, compensated);
            Assert.Empty(notifications);
        }
        else
        {
            command.Execute();
            Assert.Equal(0, item.GetProperty("health"));
            Assert.Equal(false, item.GetProperty("active"));
            Assert.Equal(new GameOverResult(true, "remaining"), item.GetProperty("outcome"));
            Assert.Equal(1, compensated);
            Assert.Equal(new GameOverResult(true, "remaining"), Assert.Single(notifications));
        }
        storage.Verify(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>()), failAfterStagingOutcome ? Moq.Times.Never() : Moq.Times.Once());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObserverFailureDoesNotRollBackTheCommit(bool observe)
    {
        var item = new GameItem();
        var journal = new TransactionalGameItem(item);
        var failure = new InvalidOperationException("notification unavailable");
        new RegisterIoCDependencyCombatCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.ApplyDamage", _ => new EmptyCommand()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", _ => new EmptyCommand()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckGameOver", _ => new ActionCommand(() =>
            journal.SetProperty(GameOverResult.PropertyName, new GameOverResult(true, null)))).Execute();
        if (observe)
        {
            var command = IoC.Resolve<ICommand>("Commands.Combat.Turn", journal, new Observer(_ => throw failure));
            Assert.Same(failure, Assert.Throws<CombatNotificationException>(command.Execute).InnerException);
        }
        else IoC.Resolve<ICommand>("Commands.Combat.Turn", journal).Execute();
        Assert.Equal(new GameOverResult(true, null), item.GetProperty(GameOverResult.PropertyName));
    }

    [Fact]
    public async Task DelayedNotificationKeepsTheResultOfItsOwnCommit()
    {
        using var reached = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(5);
        var raw = new GameItem();
        var storage = new Moq.Mock<IAtomicGameItem>(Moq.MockBehavior.Strict);
        var a = new GameOverResult(true, "A");
        var b = new GameOverResult(true, "B");
        var firstThread = 0;
        void Pause()
        {
            reached.Set();
            Assert.True(release.Wait(timeout));
        }
        storage.Setup(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(raw.Publish);
        storage.Setup(x => x.GetProperty(GameOverResult.PropertyName)).Returns(() =>
        {
            if (Environment.CurrentManagedThreadId == firstThread) Pause();
            return raw.GetProperty(GameOverResult.PropertyName);
        });
        var item = new TransactionalGameItem(storage.Object);
        CombatTurnCommand Turn(GameOverResult result, Action<GameOverResult> notify) => new(new Context(item,
            [new ActionCommand(() => item.SetProperty(GameOverResult.PropertyName, result))], new Observer(notify)));
        var first = Turn(a, result => { Pause(); Assert.Same(a, result); });
        var worker = Task.Factory.StartNew(() =>
        {
            firstThread = Environment.CurrentManagedThreadId;
            first.Execute();
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        try
        {
            Assert.True(reached.Wait(timeout));
            Assert.Same(a, raw.GetProperty(GameOverResult.PropertyName));
            var notified = false;
            Turn(b, result => { Assert.Same(b, result); notified = true; }).Execute();
            Assert.True(notified);
            Assert.Same(b, raw.GetProperty(GameOverResult.PropertyName));
        }
        finally
        {
            release.Set();
            await worker.WaitAsync(timeout);
        }
    }

    private sealed record Context(TransactionalGameItem Item, IReadOnlyList<ICommand> Steps, IGameOverObserver? Observer)
        : ICombatTurnContext;

    private sealed class Observer(Action<GameOverResult> notify) : IGameOverObserver
    {
        public void Notify(GameOverResult result) => notify(result);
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

    private sealed class TurnRoles(IGameItem item, Action<GameOverResult> stage)
        : IDamageApplicable, IEntityDisableContext, IGameOverCheckable
    {
        public int Health { get => (int)item.GetProperty("health"); set => item.SetProperty("health", value); }
        public int Damage => 5;
        public bool IsActive { set => item.SetProperty("active", value); }
        public IEnumerable<string> ActiveTeams => (bool)item.GetProperty("active") ? ["target", "remaining"] : ["remaining"];
        public void StageResult(GameOverResult result) => stage(result);
    }
}