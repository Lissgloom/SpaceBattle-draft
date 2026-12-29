using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CombatTurnContractTests : IocFixture
{
    [Fact]
    public void TurnRequiresBothDependenciesBeforeExecution()
    {
        var journal = new TransactionalGameItem(new GameItem());
        Assert.Throws<ArgumentNullException>(() => new CombatTurnSession(journal, null!));
        Assert.Throws<ArgumentNullException>(() => new CombatTurnSession(null!, Mock.Of<IGameOverCheckCommand>()));
    }

    [Fact]
    public void NegativeHealthNamesTheRejectedProperty()
    {
        var target = Mock.Of<IDamageApplicable>(item => item.Health == -1 && item.Damage == 3);
        Assert.Equal("Health", Assert.Throws<ArgumentOutOfRangeException>(new ApplyDamageCommand(target).Execute).ParamName);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TurnPublishesFreshResultOrCompensates(bool fatal, bool reject)
    {
        var previous = new GameOverResult(true, "A");
        var raw = new GameItem(new Dictionary<string, object> { ["health"] = 10, ["outcome"] = previous, ["active"] = true });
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
        var impact = new Mock<IFatalImpactTarget>();
        impact.SetupSet(x => x.IsActive = It.IsAny<bool>()).Callback<bool>(active => journal.SetProperty("active", active));
        Register("Adapters.IFatalImpactTarget", impact.Object);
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
            Assert.Equal(true, raw.GetProperty("active"));
            Assert.Same(previous, raw.GetProperty("outcome"));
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
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    public void RejectsUnstagedOrPreviousOutcome(bool fatal, bool restage, bool hasPrevious)
    {
        var previous = new GameOverResult(true, "A");
        var raw = new GameItem(new Dictionary<string, object> { ["health"] = 10, ["active"] = true });
        if (hasPrevious) raw.SetProperty("outcome", previous);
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
            Assert.Equal(fatal ? 10 : 7, journal.GetProperty("health"));
            Assert.Equal(!fatal, journal.GetProperty("active"));
            Assert.Equal(10, raw.GetProperty("health"));
            if (restage) journal.SetProperty("outcome", previous);
            return hasPrevious ? previous : new GameOverResult(true, "A");
        });
        var observer = new Mock<IGameOverObserver>();
        new RegisterIoCDependencyCombatCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IDamageApplicable", _ => damage.Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", _ => new EmptyCommand()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckGameOver", _ => new Decorator(check.Object)).Execute();
        var impact = new Mock<IFatalImpactTarget>();
        impact.SetupSet(x => x.IsActive = It.IsAny<bool>()).Callback<bool>(active => journal.SetProperty("active", active));
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFatalImpactTarget", _ => impact.Object).Execute();
        var key = fatal ? "Commands.Combat.FatalImpact" : "Commands.Combat.Turn";
        var turn = IoC.Resolve<ICommand>(key, journal, observer.Object);
        var failure = Record.Exception(turn.Execute);
        Assert.Equal(10, raw.GetProperty("health"));
        Assert.Equal("Combat turn did not stage a fresh game-over result.", Assert.IsType<InvalidOperationException>(failure).Message);
        Assert.Equal(10, journal.GetProperty("health"));
        Assert.Equal(true, raw.GetProperty("active"));
        if (hasPrevious) Assert.Same(previous, raw.GetProperty("outcome"));
        else Assert.Throws<KeyNotFoundException>(() => raw.GetProperty("outcome"));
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
