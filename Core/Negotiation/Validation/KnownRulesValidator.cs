using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class KnownRulesValidator : IRuleValidator
{
    private readonly IRuleCatalog _catalog;

    public KnownRulesValidator(IRuleCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public ValidationResult Validate(RuleSet ruleSet)
    {
        var errors = new List<string>();
        foreach (var kv in ruleSet.Values)
        {
            if (!_catalog.TryFind(kv.Key, out var definition) || definition is null)
                errors.Add($"Unknown rule '{kv.Key}'");
            else if (definition.Kind != kv.Value.Kind)
                errors.Add($"Rule '{kv.Key}' has kind {kv.Value.Kind}, expected {definition.Kind}");
            else if (definition.ValueCodec.TypeId != kv.Value.Codec.TypeId)
                errors.Add($"Rule '{kv.Key}' has codec '{kv.Value.Codec.TypeId}', expected '{definition.ValueCodec.TypeId}'");
        }

        return errors.Count == 0 ? ValidationResult.Valid : ValidationResult.Failed(errors);
    }
}
