using System;
using SpaceBattle.Lib.Negotiation.Infrastructure;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Регистрация ключей ветки rules-schema: Rules.Catalog, Rules.Parser, Rules.Parse.
// Фабрики (создание объектов) живут здесь, а не в логике. Каталог — «единый экземпляр» как стратегия в Scope.
public sealed class RulesSchemaModule : IRulesModule
{
    public const int CurrentSchemaVersion = 1;

    private readonly IRuleDefinitionSource[] _sources;

    public RulesSchemaModule() : this(new ProjectileRulesSource())
    {
    }

    public RulesSchemaModule(params IRuleDefinitionSource[] sources) =>
        _sources = sources ?? throw new ArgumentNullException(nameof(sources));

    public void Register()
    {
        var catalog = new RuleCatalog(CurrentSchemaVersion, _sources);

        IoC.Resolve<ICommand>("IoC.Register", "Rules.Catalog", _ => catalog).Execute();

        IoC.Resolve<ICommand>("IoC.Register", "Rules.Parser", _ =>
            new RuleTextParser(IoC.Resolve<IRuleCatalog>("Rules.Catalog"))).Execute();

        IoC.Resolve<ICommand>("IoC.Register", "Rules.Parse", args =>
        {
            var text = args.Length > 0 ? args[0] as string : null;
            var task = new RuleParseTask(text, IoC.Resolve<IRuleTextParser>("Rules.Parser"));
            new ParseRulesCommand(task).Execute();
            return task.Result!;
        }).Execute();
    }
}


