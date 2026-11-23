using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Регистрация ключей ветки rules-validation: Rules.Validator, Rules.Validate, Rules.ParseAndValidate.
// Требует, чтобы в Scope уже был зарегистрирован RulesSchemaModule (Rules.Catalog, Rules.Parser).
public sealed class RulesValidationModule : IRulesModule
{
    private readonly IRuleValidatorSource[] _sources;

    public RulesValidationModule() : this(new StandardValidatorsSource())
    {
    }

    public RulesValidationModule(params IRuleValidatorSource[] sources) =>
        _sources = sources ?? throw new ArgumentNullException(nameof(sources));

    public void Register()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Rules.Validator", _ =>
        {
            var catalog = IoC.Resolve<IRuleCatalog>("Rules.Catalog");
            return new CompositeRuleValidator(_sources.SelectMany(s => s.Create(catalog)));
        }).Execute();

        IoC.Resolve<ICommand>("IoC.Register", "Rules.Validate", args =>
        {
            var ruleSet = args.Length > 0 ? args[0] as RuleSet : null;
            var task = new RuleValidationTask(ruleSet, IoC.Resolve<IRuleValidator>("Rules.Validator"));
            new ValidateRulesCommand(task).Execute();
            return task.Result!;
        }).Execute();

        IoC.Resolve<ICommand>("IoC.Register", "Rules.ParseAndValidate", args =>
        {
            var text = args.Length > 0 ? args[0] as string : null;
            var task = new ParseAndValidateTask(
                text,
                IoC.Resolve<IRuleTextParser>("Rules.Parser"),
                IoC.Resolve<IRuleValidator>("Rules.Validator"));

            new MacroCommand(new List<ICommand>
            {
                new ParseRulesCommand(task),
                new ValidateRulesCommand(task)
            }).Execute();

            return task.Outcome;
        }).Execute();
    }
}


