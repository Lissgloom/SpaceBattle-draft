using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CombatTurnTests : IocFixture
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TurnPublishesOnlyAfterEveryStepSucceeds(bool failAfterStagingOutcome)
    {
        var original = new GameOverResult(false, null);
        var item = new GameItem(new Dictionary<string, object> { ["health"] = 5, ["active"] = true, ["outcome"] = original });
        var journal = new TransactionalGameItem(item);
        var failure = new InvalidOperationException("Publication failed");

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
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.Combat.Turn", item));
        var command = IoC.Resolve<ICommand>("Commands.Combat.Turn", journal);
        if (failAfterStagingOutcome)
        {
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(command.Execute));
            Assert.Equal(5, item.GetProperty("health"));
            Assert.Equal(true, item.GetProperty("active"));
            Assert.Same(original, item.GetProperty("outcome"));
        }
        else
        {
            command.Execute();
            Assert.Equal(0, item.GetProperty("health"));
            Assert.Equal(false, item.GetProperty("active"));
            Assert.Equal(new GameOverResult(true, "remaining"), item.GetProperty("outcome"));
        }
        ArchitectureContractAssert.GameCommand<CombatTurnCommand>();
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