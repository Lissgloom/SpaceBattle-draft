using System;
using SpaceBattle.Lib.Negotiation.Infrastructure;

namespace SpaceBattle.Lib.Negotiation.Schema;

public sealed class RulesSchemaModule : IRulesModule
{
    public const int CurrentSchemaVersion = 1;

    private readonly IRuleDefinitionSource[] _sources;

    public RulesSchemaModule() : this(new ProjectileRulesSource())
    {
    }

    public RulesSchemaModule(params IRuleDefinitionSource[] sources) =>
        _sources = (sources ?? throw new ArgumentNullException(nameof(sources))).ToArray();

    public void Register()
    {
        var catalog = new RuleCatalog(CurrentSchemaVersion, _sources);

        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Rules.Catalog"] = RuleModuleFactory.NoArguments(() => catalog),
            ["Rules.Parser"] = RuleModuleFactory.NoArguments(() => new RuleTextParser(IoC.Resolve<IRuleCatalog>("Rules.Catalog"))),
            ["Rules.Parse"] = RuleModuleFactory.One((string text) =>
            {
                var task = new RuleParseTask(text, IoC.Resolve<IRuleTextParser>("Rules.Parser"));
                new ParseRulesCommand(task).Execute();
                return task.Result!;
            })
        }, rejectExisting: true).Execute();
    }
}
