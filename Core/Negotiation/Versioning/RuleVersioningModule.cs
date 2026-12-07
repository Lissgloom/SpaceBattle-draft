using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleVersioningModule : IRulesModule
{
    public void Register()
    {
        RuleVersionManager? manager = null;
        IoC.Resolve<ICommand>("IoC.Register", "Rules.Versioning.Manager", args =>
        {
            if (manager is not null) return manager;
            if (args.Length != 1 || args[0] is not RuleSet schema)
                throw new ArgumentException("Initial schema is required.");
            return manager = new RuleVersionManager(schema, IoC.Resolve<IRuleValidator>("Rules.Validator"));
        }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Rules.Versioning.StartAdmission", _ =>
            manager ?? throw new InvalidOperationException("Initialize Rules.Versioning.Manager first.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Rules.Versioning.Confirm", args =>
        {
            if (manager is null)
                throw new InvalidOperationException("Initialize Rules.Versioning.Manager first.");
            return new ConfirmRulesCommand(new RuleConfirmationContext(manager));
        }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Rules.Versioning.Apply", args =>
            new ApplyConfirmedRulesCommand(new ScopedRuleActivation((IRuleStartAdmission)args[0], (int)args[1],
                IoC.Resolve<Scope>("Scopes.Current")))).Execute();
    }
}
