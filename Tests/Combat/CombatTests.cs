using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class CombatTests : IocFixture
{
    [Theory][InlineData(10, 3, 7)][InlineData(3, int.MaxValue, 0)][InlineData(10, 0, 10)][InlineData(0, 0, 0)] public void DamageSaturates(int health, int damage, int expected) { var target = new Mock<IDamageApplicable>(); target.SetupProperty(x => x.Health, health);  target.SetupGet(x => x.Damage).Returns(damage); new ApplyDamageCommand(target.Object).Execute(); var disable = new Mock<IEntityDisableContext>(); disable.SetupGet(x => x.Health).Returns(() => target.Object.Health); new DisableEntityCommand(disable.Object).Execute(); Assert.Equal(expected, target.Object.Health); disable.VerifySet(x => x.IsActive = false, expected == 0 ? Times.Once() : Times.Never()); }
    [Fact] public void RejectsNegativeDamage() { var target = new Mock<IDamageApplicable>(); target.SetupGet(x => x.Damage).Returns(-1); Assert.Throws<ArgumentOutOfRangeException>(() => new ApplyDamageCommand(target.Object).Execute()); }
    [Theory][InlineData(0, true, null)][InlineData(1, true, "A")][InlineData(2, false, null)] public void WinnerDependsOnDistinctTeams(int count, bool ended, string? winner) { var target = new Mock<IGameOverCheckable>(); target.SetupGet(x => x.ActiveTeams).Returns(new[] { "A", "B" }.Take(count).SelectMany(team => new[] { team, team })); new CheckGameOverCommand(target.Object).Execute(); target.Verify(x => x.StageResult(new GameOverResult(ended, winner)), Times.Once); }
    [Fact] public void CommandsAreResolvedThroughAdapters() { var target = new Mock<IDamageApplicable>(); IoC.Resolve<ICommand>("IoC.Register", "Adapters.IDamageApplicable", (object[] _) => target.Object).Execute(); new RegisterIoCDependencyCombatCommand().Execute(); Assert.IsType<ApplyDamageCommand>(IoC.Resolve<ICommand>("Commands.ApplyDamage", new GameItem())); Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.ApplyDamage")); }
}
