using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class RuleReentrancyTests
{
    private sealed class Hook : IRuleValidatorSource, IRuleValidator
    {
        public Action? Callback { get; set; }
        public IEnumerable<IRuleValidator> Create(IRuleCatalog catalog) => [this];
        public ValidationResult Validate(RuleSet ruleSet)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return ValidationResult.Valid;
        }
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(101, true)]
    [InlineData(101, false)]
    public void InitializationCannotPublishNestedManager(int damage, bool reenter)
    {
        using var fixture = new IocFixture();
        new RulesSchemaModule().Register();
        var hook = new Hook();
        if (reenter) new RulesValidationModule(new StandardValidatorsSource(), hook).Register();
        else new RulesValidationModule().Register();
        new RuleVersioningModule().Register();
        static RuleSet Rules(int value) => new RuleSetBuilder()
            .With("ProjectileSpeed", RuleValue.OfNumber(5))
            .With("HasWeapon", RuleValue.OfBoolean(true))
            .With("ProjectileDamage", RuleValue.OfInteger(value)).Build(1);
        const string key = "Rules.Versioning.Manager";
        Exception? nested = null;
        hook.Callback = () => nested = Record.Exception(() => IoC.Resolve<IRuleVersionManager>(key, Rules(7)).Confirm(1));
        if (damage == 101)
        {
            Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>(key, Rules(damage)));
            Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleStartAdmission>("Rules.Versioning.StartAdmission"));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>(key));
        }
        var valid = Rules(5);
        var manager = IoC.Resolve<IRuleVersionManager>(key, valid);
        if (reenter) Assert.IsType<InvalidOperationException>(nested);
        Assert.Same(manager, IoC.Resolve<IRuleVersionManager>(key));
        Assert.Same(valid, manager.Current.Schema);
        Assert.Equal(1, manager.Current.Version);
        Assert.False(manager.Current.IsConfirmed);
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleVersionManager>(key, Rules(7)));
        var session = IoC.Resolve<NegotiatedRuleSession>("Rules.Session.Create", Rules(7), new[] { "a" });
        Assert.True(session.Agreement.ConfirmByParticipant("a", 1));
        Assert.False(manager.Current.IsConfirmed);
    }

    private sealed class Validator : IRuleValidator
    {
        public Action? DuringValidation { get; set; }

        public ValidationResult Validate(RuleSet ruleSet)
        {
            var callback = DuringValidation;
            if (callback is null) return ValidationResult.Valid;
            DuringValidation = null;
            callback();
            return ValidationResult.Failed(["rejected"]);
        }
    }

    [Fact]
    public void ValidationAllowsReadsOnlyAndReleasesGuardOnRejection()
    {
        var schema = new RuleSetBuilder().Build(1);
        var validator = new Validator();
        var manager = new RuleVersionManager(schema, validator);
        manager.Confirm(1);
        var snapshot = manager.Current;
        validator.DuringValidation = () =>
        {
            Assert.Same(snapshot, manager.RequireConfirmed(1));
            Assert.Throws<InvalidOperationException>(() => manager.UpdateSchema(schema));
            Assert.Throws<InvalidOperationException>(() => manager.Confirm(1));
            Assert.Throws<InvalidOperationException>(() => manager.WithConfirmed(1, _ => { }));
        };
        Assert.Throws<ArgumentException>(() => manager.UpdateSchema(schema));
        Assert.Same(snapshot, manager.RequireConfirmed(1));
        manager.UpdateSchema(schema);
        Assert.Equal(2, manager.Current.Version);
    }

    [Fact]
    public void RejectedUpdatePreservesVotesWithoutAcceptingNestedVote()
    {
        var schema = new RuleSetBuilder().Build(1);
        var validator = new Validator();
        var agreement = new MultiPartyRuleAgreement(schema, validator, ["a", "b", "c"]);
        Assert.False(agreement.ConfirmByParticipant("a", 1));
        validator.DuringValidation = () =>
            Assert.Throws<InvalidOperationException>(() => agreement.ConfirmByParticipant("b", 1));
        Assert.Throws<ArgumentException>(() => agreement.UpdateSchema(schema));
        Assert.False(agreement.ConfirmByParticipant("c", 1));
        Assert.True(agreement.ConfirmByParticipant("b", 1));
    }
}
