using SpaceBattle.Lib.Negotiation.Adapters;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Versioning;

public interface IRuleActivationContext
{
    IRuleStartAdmission Admission { get; }
    int ExpectedVersion { get; }
    void Publish(RuleSet rules, IReadOnlyGameItem adapter);
}

public sealed class ApplyConfirmedRulesCommand(IRuleActivationContext context) : ICommand
{
    private readonly IRuleActivationContext _context = context ?? throw new ArgumentNullException(nameof(context));

    public void Execute() => _context.Admission.WithConfirmed(_context.ExpectedVersion,
        version => _context.Publish(version.Schema, new RuleSetAdapter(version.Schema)));
}

internal sealed class ScopedRuleActivation(IRuleStartAdmission admission, int version, Scope scope, RuleSet? expectedRules = null) : IRuleActivationContext
{
    public IRuleStartAdmission Admission => admission;
    public int ExpectedVersion => version;

    public void Publish(RuleSet rules, IReadOnlyGameItem adapter)
    {
        if (expectedRules is not null && !ReferenceEquals(expectedRules, rules))
            throw new InvalidOperationException("The agreed rules do not match the requested snapshot.");
        scope.RegisterBatch(new Dictionary<string, Func<object[], object>>
        {
            ["Rules.Active.Set"] = _ => rules,
            ["Rules.Active.Adapter"] = _ => adapter
        }, rejectExisting: true);
    }
}