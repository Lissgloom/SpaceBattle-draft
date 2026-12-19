using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FatalCollisionTests : IocFixture
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void RegisteredFatalImpactIgnoresHealthAndPublishesOnlyOnSuccess(bool reject, bool observe)
    {
        ArchitectureContractAssert.GameCommand<DisableOnImpactCommand>();
        var raw = new GameItem(new Dictionary<string, object> { ["health"] = 1000, ["active"] = true });
        var storage = new Mock<IAtomicGameItem>();
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        var failure = new InvalidOperationException("Publication rejected.");
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(changes =>
            {
                Assert.Equal(2, changes.Count);
                Assert.Equal(true, raw.GetProperty("active"));
                if (reject) throw failure;
                raw.Publish(changes);
            });
        var journal = new TransactionalGameItem(storage.Object);
        var target = new Mock<IFatalImpactTarget>();
        target.SetupSet(x => x.IsActive = false).Callback(() => journal.SetProperty("active", false));
        var outcome = new Mock<IGameOverCheckable>();
        outcome.SetupGet(x => x.ActiveTeams).Returns(() => (bool)journal.GetProperty("active") ? ["A", "B"] : new[] { "A" });
        outcome.Setup(x => x.StageResult(It.IsAny<GameOverResult>())).Callback<GameOverResult>(
            result => journal.SetProperty(GameOverResult.PropertyName, result));
        var observer = new Mock<IGameOverObserver>();
        var winner = new GameOverResult(true, "A");
        observer.Setup(x => x.Notify(winner)).Callback(() => Assert.Equal(winner, raw.GetProperty(GameOverResult.PropertyName)));

        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFatalImpactTarget", (Func<object[], object>)(_ => target.Object)).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IGameOverCheckable", (Func<object[], object>)(_ => outcome.Object)).Execute();
        new RegisterIoCDependencyCombatCommand().Execute();
        const string key = "Commands.Combat.FatalImpact";
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key));
        var impact = observe ? IoC.Resolve<ICommand>(key, journal, observer.Object) : IoC.Resolve<ICommand>(key, journal);
        if (reject)
        {
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(impact.Execute));
            Assert.Throws<KeyNotFoundException>(() => raw.GetProperty(GameOverResult.PropertyName));
        }
        else
        {
            impact.Execute();
            Assert.Equal(winner, raw.GetProperty(GameOverResult.PropertyName));
        }
        Assert.Equal(reject, raw.GetProperty("active"));
        Assert.Equal(1000, raw.GetProperty("health"));
        observer.Verify(x => x.Notify(winner), observe && !reject ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VictoryRequiresBothTargetsToBeDisabled(bool rejectCollision)
    {
        var raw = new GameItem(new Dictionary<string, object>
        {
            ["first.health"] = 4, ["first.active"] = true,
            ["last.health"] = 9, ["last.active"] = true
        });
        var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        var rejection = new InvalidOperationException("Collision update rejected.");
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(changes =>
            {
                if (rejectCollision && changes.ContainsKey("last.active")) throw rejection;
                raw.Publish(changes);
            });
        var journal = new TransactionalGameItem(storage.Object);
        var observed = new List<GameOverResult>();
        var observer = new Mock<IGameOverObserver>(MockBehavior.Strict);
        observer.Setup(x => x.Notify(It.IsAny<GameOverResult>())).Callback<GameOverResult>(result =>
        {
            Assert.Same(result, raw.GetProperty(GameOverResult.PropertyName));
            observed.Add(result);
        });

        new CombatTurnCommand(BuildTurn("first", 4)).Execute();
        var undecided = Assert.Single(observed);
        Assert.Equal(new GameOverResult(false, null), undecided);
        Assert.Equal(false, raw.GetProperty("first.active"));
        Assert.Equal(true, raw.GetProperty("last.active"));

        var collision = new CombatTurnCommand(BuildTurn("last", 9));
        if (rejectCollision)
        {
            Assert.Same(rejection, Assert.Throws<InvalidOperationException>(collision.Execute));
            Assert.Equal(9, raw.GetProperty("last.health"));
            Assert.Equal(true, raw.GetProperty("last.active"));
            Assert.Same(undecided, raw.GetProperty(GameOverResult.PropertyName));
            Assert.Single(observed);
        }
        else
        {
            collision.Execute();
            Assert.Equal(0, raw.GetProperty("last.health"));
            Assert.Equal(false, raw.GetProperty("last.active"));
            Assert.Equal([undecided, new GameOverResult(true, "A")], observed);
        }

        ICombatTurnContext BuildTurn(string target, int damage)
        {
            var role = new DamageRole(journal, target, damage);
            var outcome = new Mock<IGameOverCheckable>(MockBehavior.Strict);
            outcome.SetupGet(x => x.ActiveTeams).Returns(ActiveTeams);
            outcome.Setup(x => x.StageResult(It.IsAny<GameOverResult>()))
                .Callback<GameOverResult>(result => journal.SetProperty(GameOverResult.PropertyName, result));
            return new Turn(new CombatTurnSession(journal, new CheckGameOverCommand(outcome.Object)),
                [new ApplyDamageCommand(role), new DisableEntityCommand(role)], observer.Object);
        }

        IEnumerable<string> ActiveTeams()
        {
            yield return "A";
            if ((bool)journal.GetProperty("first.active")) yield return "B";
            if ((bool)journal.GetProperty("last.active")) yield return "B";
        }
    }

    private sealed record Turn(ICombatTurnSession Session, IReadOnlyList<ICommand> Steps, IGameOverObserver Observer)
        : ICombatTurnContext;

    private sealed class DamageRole(IGameItem item, string key, int damage) : IDamageApplicable, IEntityDisableContext
    {
        public int Health { get => (int)item.GetProperty(key + ".health"); set => item.SetProperty(key + ".health", value); }
        public int Damage => damage;
        public bool IsActive { set => item.SetProperty(key + ".active", value); }
    }
}
