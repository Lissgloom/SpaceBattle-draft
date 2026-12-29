using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class ScenarioRulesTests : IocFixture
{
    [Fact]
    public void ExtensionRulesAreValidatedAndActivatedTogether()
    {
        new RulesSchemaModule(new ProjectileRulesSource(), new ScenarioRules()).Register();
        new RulesValidationModule().Register();
        new RuleVersioningModule().Register();
        const string text = "ProjectileSpeed=5\nProjectileDamage=10\nHasWeapon=true\nFuelPerMove=2\nAmmoLimit=4\nFatalObstacles=true\nRefuelAmount=3";
        Assert.False(IoC.Resolve<CheckedRules>("Rules.ParseAndValidate", text.Replace("AmmoLimit=4", "AmmoLimit=-1", StringComparison.Ordinal)).IsAcceptable);
        var checkedRules = IoC.Resolve<CheckedRules>("Rules.ParseAndValidate", text);
        Assert.True(checkedRules.IsAcceptable);
        var rules = Assert.IsType<RuleSet>(checkedRules.RuleSet);
        var session = IoC.Resolve<NegotiatedRuleSession>("Rules.Session.Create", rules, new[] { "a", "b" });
        Assert.False(session.Agreement.ConfirmByParticipant("a", 1));
        Assert.True(session.Agreement.ConfirmByParticipant("b", 1));
        var game = session.Start(1, rules);
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Same(rules, IoC.Resolve<RuleSet>("Rules.Active.Set"));
            var settings = IoC.Resolve<IReadOnlyGameItem>("Rules.Active.Adapter");
            Assert.Equal(2, Assert.IsType<RuleValue>(settings.GetProperty("FuelPerMove")).Number);
            Assert.Equal(4, Assert.IsType<RuleValue>(settings.GetProperty("AmmoLimit")).Number);
            Assert.True(Assert.IsType<RuleValue>(settings.GetProperty("FatalObstacles")).Flag);
            Assert.Equal(3, Assert.IsType<RuleValue>(settings.GetProperty("RefuelAmount")).Number);
            Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("IoC.Register", "Rules.Test", (Func<object[], object>)(_ => rules)).Execute());
        }), game).Execute();
    }

    private sealed class ScenarioRules : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions =>
        [
            new("FuelPerMove", RuleKind.Integer, Min: 0, Max: 100),
            new("AmmoLimit", RuleKind.Integer, Min: 0, Max: 100),
            new("FatalObstacles", RuleKind.Boolean),
            new("RefuelAmount", RuleKind.Integer, Min: 1, Max: 100)
        ];
    }
}