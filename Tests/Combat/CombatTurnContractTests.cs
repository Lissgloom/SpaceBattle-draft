using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CombatTurnContractTests : IocFixture
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void TurnPublishesFreshResultOrCompensates(bool fatal, bool reject)
    {
        var previous = new GameOverResult(true, "A");
        var raw = new GameItem(new Dictionary<string, object> { ["health"] = 10, ["outcome"] = previous });
        var failure = new InvalidOperationException("Publish");
        var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        var journal = new TransactionalGameItem(storage.Object);
        var damage = new Mock<IDamageApplicable>();
        damage.SetupGet(x => x.Health).Returns(() => (int)journal.GetProperty("health"));
        damage.SetupSet(x => x.Health = It.IsAny<int>()).Callback<int>(h => journal.SetProperty("health", h));
        damage.SetupGet(x => x.Damage).Returns(3);
        var check = new Mock<IGameOverCheckable>();
        check.SetupGet(x => x.ActiveTeams).Returns(["A"]);
        check.Setup(x => x.StageResult(It.IsAny<GameOverResult>()))
            .Callback<GameOverResult>(result => journal.SetProperty("outcome", result));
        var decorator = new Decorator(new CheckGameOverCommand(check.Object));
        var observer = new Mock<IGameOverObserver>();
        new RegisterIoCDependencyCombatCommand().Execute();
        void Register(string key, object value) =>
            IoC.Resolve<ICommand>("IoC.Register", key, _ => value).Execute();
        Register("Adapters.IDamageApplicable", damage.Object);
        Register("Adapters.IFatalImpactTarget", Mock.Of<IFatalImpactTarget>());
        Register("Commands.CheckGameOver", decorator);
        var ammo = 1;
        var registry = new List<int>();
        var shot = new Mock<ICommand>();
        shot.As<ITransactionalOperation>().Setup(x => x.Apply(It.IsAny<ITransactionContext>()))
            .Callback<ITransactionContext>(context =>
            {
                ammo--;
                registry.Add(1);
                context.OnRollback(() => { ammo++; registry.Remove(1); });
            });
        Register("Commands.DisableEntity", new MacroCommand([shot.Object]));
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(changes =>
            {
                Assert.Same(decorator.Result, changes["outcome"]);
                Assert.NotSame(previous, decorator.Result);
                if (!fatal)
                {
                    Assert.Equal(7, changes["health"]);
                    Assert.Equal(0, ammo);
                    Assert.Single(registry);
                }
                if (reject) throw failure;
                raw.Publish(changes);
            });
        var key = fatal ? "Commands.Combat.FatalImpact" : "Commands.Combat.Turn";
        var turn = IoC.Resolve<ICommand>(key, journal, observer.Object);
        if (reject)
        {
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(turn.Execute));
            Assert.Equal(10, raw.GetProperty("health"));
            Assert.Equal(1, ammo);
            Assert.Empty(registry);
            observer.VerifyNoOtherCalls();
        }
        else
        {
            turn.Execute();
            Assert.Same(decorator.Result, raw.GetProperty("outcome"));
            observer.Verify(x => x.Notify(It.Is<GameOverResult>(r => ReferenceEquals(r, decorator.Result))), Times.Once);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DecoratorCannotReturnPreviousOutcome(bool restage)
    {
        var previous = new GameOverResult(true, "A");
        var raw = new GameItem(new Dictionary<string, object> { ["health"] = 10, ["outcome"] = previous });
        var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(raw.Publish);
        var journal = new TransactionalGameItem(storage.Object);
        var damage = new Mock<IDamageApplicable>();
        damage.SetupGet(x => x.Health).Returns(() => (int)journal.GetProperty("health"));
        damage.SetupGet(x => x.Damage).Returns(3);
        damage.SetupSet(x => x.Health = It.IsAny<int>()).Callback<int>(h => journal.SetProperty("health", h));
        var check = new Mock<IGameOverCheckCommand>(MockBehavior.Strict);
        check.Setup(x => x.EvaluateAndStage()).Returns(() =>
        {
            Assert.Equal(7, journal.GetProperty("health"));
            Assert.Equal(10, raw.GetProperty("health"));
            if (restage) journal.SetProperty("outcome", previous);
            return previous;
        });
        var observer = new Mock<IGameOverObserver>();
        new RegisterIoCDependencyCombatCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IDamageApplicable", _ => damage.Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", _ => new EmptyCommand()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckGameOver", _ => new Decorator(check.Object)).Execute();
        var turn = IoC.Resolve<ICommand>("Commands.Combat.Turn", journal, observer.Object);
        var failure = Record.Exception(turn.Execute);
        Assert.Equal(10, raw.GetProperty("health"));
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Equal(10, journal.GetProperty("health"));
        Assert.Same(previous, raw.GetProperty("outcome"));
        check.Verify(x => x.EvaluateAndStage(), Times.Once);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Never);
        observer.VerifyNoOtherCalls();
    }

    private sealed class Decorator(IGameOverCheckCommand inner) : IGameOverCheckCommand
    {
        public GameOverResult? Result { get; private set; }
        public GameOverResult EvaluateAndStage() => Result = inner.EvaluateAndStage();
        public void Execute() => EvaluateAndStage();
    }
}
