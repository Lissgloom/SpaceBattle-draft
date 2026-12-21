using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleVersioningModule : IRulesModule
{
    public void Register()
    {
        RuleVersionManager? manager = null;
        var gate = new object();
        RuleVersionManager RequireManager()
        {
            lock (gate) return manager ?? throw new InvalidOperationException("Initialize Rules.Versioning.Manager first.");
        }
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Rules.Versioning.Manager"] = args =>
            {
                RuleVersionManager existing;
                lock (gate)
                {
                    if (args.Length == 0 && manager is not null) return manager;
                    if (args is not [RuleSet initial]) throw new ArgumentException("Expected one rules snapshot.", nameof(args));
                    if (manager is null) return manager = new RuleVersionManager(initial, IoC.Resolve<IRuleValidator>("Rules.Validator"));
                    existing = manager;
                }
                var requested = (RuleSet)args[0];
                if (requested.Values.Values.Any(value => value.Codec is null) ||
                    existing.Current.Schema.ToCanonicalText() != requested.ToCanonicalText())
                    throw new InvalidOperationException("Different rules require Rules.Session.Create or a separate game Scope.");
                return existing;
            },
            ["Rules.Versioning.StartAdmission"] = RuleModuleFactory.NoArguments(RequireManager),
            ["Rules.Versioning.Confirm"] = RuleModuleFactory.NoArguments(() => new ConfirmRulesCommand(new RuleConfirmationContext(RequireManager()))),
            ["Rules.Session.Create"] = args => args is [RuleSet schema, IEnumerable<string> participants]
                ? new NegotiatedRuleSession(new MultiPartyRuleAgreement(schema, IoC.Resolve<IRuleValidator>("Rules.Validator"), participants),
                    IoC.Resolve<Scope>("Scopes.Current"))
                : throw new ArgumentException("Expected rules and participants.", nameof(args)),
            ["Rules.Versioning.Apply"] = args => args is [IRuleStartAdmission admission, int version] && version > 0
                ? new ApplyConfirmedRulesCommand(new ScopedRuleActivation(admission, version, IoC.Resolve<Scope>("Scopes.Current")))
                : throw new ArgumentException("Expected admission and a positive version.", nameof(args))
        }, rejectExisting: true).Execute();
    }
}
