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

    public void Execute()
    {
        var rules = _context.Admission.RequireConfirmed(_context.ExpectedVersion).Schema;
        _context.Publish(rules, new RuleSetAdapter(rules));
    }
}

internal sealed class ScopedRuleActivation(IRuleStartAdmission admission, int version, Scope scope) : IRuleActivationContext
{
    public IRuleStartAdmission Admission => admission;
    public int ExpectedVersion => version;

    public void Publish(RuleSet rules, IReadOnlyGameItem adapter) => scope.RegisterBatch(new Dictionary<string, Func<object[], object>>
    {
        ["Rules.Active.Set"] = _ => rules,
        ["Rules.Active.Adapter"] = _ => adapter
    }, rejectExisting: false);
}