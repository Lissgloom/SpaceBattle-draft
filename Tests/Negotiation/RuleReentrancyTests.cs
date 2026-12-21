using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class RuleReentrancyTests
{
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
