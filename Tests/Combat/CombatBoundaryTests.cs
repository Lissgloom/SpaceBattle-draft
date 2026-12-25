using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class CombatBoundaryTests : IocFixture
{
    [Fact]
    public void InvalidCommandPlanDoesNotApplyDamage()
    {
        var target = new Mock<IDamageApplicable>();
        target.SetupGet(x => x.Health).Returns(10);
        target.SetupGet(x => x.Damage).Returns(5);
        var context = new Mock<ICombatTurnContext>(MockBehavior.Strict);
        context.SetupGet(x => x.Steps).Returns([new ApplyDamageCommand(target.Object), null!]);
        Assert.Throws<ArgumentException>(new CombatTurnCommand(context.Object).Execute);
        context.SetupGet(x => x.Steps).Returns([]);
        Assert.Contains("plan", Assert.Throws<ArgumentException>(new CombatTurnCommand(context.Object).Execute).Message);
        target.VerifySet(x => x.Health = It.IsAny<int>(), Times.Never);
    }
    [Fact] public void NegativeHealthNeverWrites()
    {
        var target = new Mock<IDamageApplicable>();
        target.SetupGet(x => x.Health).Returns(-1);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ApplyDamageCommand(target.Object).Execute());
        target.VerifySet(x => x.Health = It.IsAny<int>(), Times.Never);
        var disable = new Mock<IEntityDisableContext>();
        disable.SetupGet(x => x.Health).Returns(-1);
        Assert.Throws<ArgumentOutOfRangeException>(() => new DisableEntityCommand(disable.Object).Execute());
        disable.VerifySet(x => x.IsActive = It.IsAny<bool>(), Times.Never);
    }

    [Fact] public void InvalidTeamsDoNotPublishResult()
    {
        var context = new Mock<IGameOverCheckable>();
        context.SetupGet(x => x.ActiveTeams).Returns((IEnumerable<string>)null!);
        Assert.Throws<ArgumentNullException>(() => new CheckGameOverCommand(context.Object).Execute());
        context.SetupGet(x => x.ActiveTeams).Returns(new[] { "A", "B", null! });
        Assert.Throws<ArgumentNullException>(() => new CheckGameOverCommand(context.Object).Execute());
        context.Verify(x => x.StageResult(It.IsAny<GameOverResult>()), Times.Never);
    }

    [Fact] public void AllFactoriesResolveNarrowAdapters()
    {
        new RegisterIoCDependencyCombatCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IDamageApplicable", _ => new Mock<IDamageApplicable>().Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IEntityDisableContext", _ => new Mock<IEntityDisableContext>().Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IGameOverCheckable", _ => new Mock<IGameOverCheckable>().Object).Execute();
        foreach (var key in new[] { "Commands.ApplyDamage", "Commands.DisableEntity", "Commands.CheckGameOver" })
        {
            Assert.NotNull(IoC.Resolve<ICommand>(key, new GameItem()));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, (object)null!));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, new GameItem(), new GameItem()));
        }
    }
}