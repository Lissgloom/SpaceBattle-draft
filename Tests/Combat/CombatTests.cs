using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class CombatTests : IocFixture
{
    [Theory][InlineData(10, 3, 7)][InlineData(3, 10, 0)][InlineData(0, 0, 0)] public void DamageSaturates(int health, int damage, int expected) { var target = new Mock<IDamageable>(); target.SetupProperty(x => x.Health, health); target.SetupProperty(x => x.IsActive, true); target.SetupGet(x => x.Damage).Returns(damage); new ApplyDamageCommand(target.Object).Execute(); new DisableEntityCommand(target.Object).Execute(); Assert.Equal(expected, target.Object.Health); Assert.Equal(expected > 0, target.Object.IsActive); }
    [Fact] public void RejectsNegativeDamage() { var target = new Mock<IDamageable>(); target.SetupGet(x => x.Damage).Returns(-1); Assert.Throws<ArgumentOutOfRangeException>(() => new ApplyDamageCommand(target.Object).Execute()); }
    [Theory][InlineData(0, true, null)][InlineData(1, true, "A")][InlineData(2, false, null)] public void WinnerDependsOnDistinctTeams(int count, bool ended, string? winner) { var target = new Mock<IGameOverCheckable>(); target.SetupGet(x => x.ActiveTeams).Returns(new[] { "A", "B" }.Take(count)); new CheckGameOverCommand(target.Object).Execute(); target.VerifySet(x => x.IsGameOver = ended); target.VerifySet(x => x.Winner = winner); }
    [Fact] public void CommandsAreResolvedThroughAdapters() { var target = new Mock<IDamageable>(); Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IDamageable", (object[] _) => target.Object).Execute(); new RegisterIoCDependencyCombatCommand(Ioc).Execute(); Assert.IsType<ApplyDamageCommand>(Ioc.Resolve<ICommand>("Commands.ApplyDamage", new GameItem())); Assert.Throws<ArgumentException>(() => Ioc.Resolve<ICommand>("Commands.ApplyDamage")); }
}
