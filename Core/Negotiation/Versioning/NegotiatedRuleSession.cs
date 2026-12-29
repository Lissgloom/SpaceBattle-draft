using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Versioning;

public sealed class NegotiatedRuleSession
{
    private readonly Scope _parent;

    internal NegotiatedRuleSession(MultiPartyRuleAgreement agreement, Scope parent)
    {
        Agreement = agreement;
        _parent = parent;
    }

    public IRuleAgreementSession Agreement { get; }

    public Scope Start(int expectedRevision, RuleSet expectedRules)
    {
        ArgumentNullException.ThrowIfNull(expectedRules);
        var scope = new Scope(_parent);
        new ApplyConfirmedRulesCommand(new ScopedRuleActivation(Agreement, expectedRevision, scope, expectedRules)).Execute();
        scope.Freeze();
        return scope;
    }
}
