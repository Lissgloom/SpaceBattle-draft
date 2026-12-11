using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class RulesValidationModule : IRulesModule
{
    private readonly IRuleValidatorSource[] _sources;

    public RulesValidationModule() : this(new StandardValidatorsSource())
    {
    }

    public RulesValidationModule(params IRuleValidatorSource[] sources) =>
        _sources = (sources ?? throw new ArgumentNullException(nameof(sources))).ToArray();

    public void Register()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Rules.Validator"] = RuleModuleFactory.NoArguments(() =>
            {
                var catalog = IoC.Resolve<IRuleCatalog>("Rules.Catalog");
                return new CompositeRuleValidator(_sources.SelectMany(s => s.Create(catalog)));
            }),

            ["Rules.Validate"] = RuleModuleFactory.One((RuleSet ruleSet) =>
            {
                var task = new RuleValidationTask(ruleSet, IoC.Resolve<IRuleValidator>("Rules.Validator"));
                new ValidateRulesCommand(task).Execute();
                return task.Result!;
            }),
            ["Rules.ParseAndValidate"] = RuleModuleFactory.One((string text) =>
            {
                var task = new ParseAndValidateTask(
                    text,
                    IoC.Resolve<IRuleTextParser>("Rules.Parser"),
                    IoC.Resolve<IRuleValidator>("Rules.Validator"));
                new MacroCommand([new ParseRulesCommand(task), new ValidateRulesCommand(task)]).Execute();
                return task.Outcome;
            })
        }, rejectExisting: true).Execute();
    }
}
