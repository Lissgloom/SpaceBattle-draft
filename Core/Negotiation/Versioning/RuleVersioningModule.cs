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
        var isInitializing = false;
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
                    NegotiationGuard.RejectState(isInitializing, "Rules manager initialization is in progress.");
                    if (args.Length == 0 && manager is not null) return manager;
                    NegotiationGuard.RejectArgument(args is not [RuleSet], "Expected one rules snapshot.", nameof(args));
                    var initial = (RuleSet)args[0];
                    if (manager is null)
                    {
                        isInitializing = true;
                        try
                        {
                            var created = new RuleVersionManager(initial, IoC.Resolve<IRuleValidator>("Rules.Validator"));
                            manager = created;
                            return created;
                        }
                        finally { isInitializing = false; }
                    }
                    existing = manager;
                }
                var requested = (RuleSet)args[0];
                NegotiationGuard.RejectState(existing.Current.Schema.ToCanonicalText() != requested.ToCanonicalText(),
                    "Different rules require Rules.Session.Create or a separate game Scope.");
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
