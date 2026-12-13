using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FatalCollisionTests
{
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
            return new Turn(journal, [new ApplyDamageCommand(role), new DisableEntityCommand(role), new CheckGameOverCommand(outcome.Object)], observer.Object);
        }

        IEnumerable<string> ActiveTeams()
        {
            yield return "A";
            if ((bool)journal.GetProperty("first.active")) yield return "B";
            if ((bool)journal.GetProperty("last.active")) yield return "B";
        }
    }

    private sealed record Turn(TransactionalGameItem Item, IReadOnlyList<ICommand> Steps, IGameOverObserver Observer)
        : ICombatTurnContext;

    private sealed class DamageRole(IGameItem item, string key, int damage) : IDamageApplicable, IEntityDisableContext
    {
        public int Health { get => (int)item.GetProperty(key + ".health"); set => item.SetProperty(key + ".health", value); }
        public int Damage => damage;
        public bool IsActive { set => item.SetProperty(key + ".active", value); }
    }
}
