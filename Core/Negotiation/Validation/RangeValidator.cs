using System;
using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class RangeValidator : IRuleValidator
{
    private readonly IRuleCatalog _catalog;

    public RangeValidator(IRuleCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public ValidationResult Validate(RuleSet ruleSet)
    {
        var errors = new List<string>();
        foreach (var kv in ruleSet.Values)
        {
            if (!_catalog.TryFind(kv.Key, out var definition) || definition is null)
                continue;
            if (!definition.ValueCodec.IsNumeric || kv.Value.Kind != definition.Kind ||
                kv.Value.Codec?.TypeId != definition.ValueCodec.TypeId)
                continue;

            var number = kv.Value.Number;
            if (!double.IsFinite(number))
            {
                errors.Add($"Rule '{kv.Key}' must be a finite number");
                continue;
            }

            if (definition.Kind == RuleKind.Integer && number != Math.Round(number))
                errors.Add($"Rule '{kv.Key}' must be an integer");

            if (definition.Min is { } min && number < min)
                errors.Add($"Rule '{kv.Key}' = {number} is below minimum {min}");
            if (definition.Max is { } max && number > max)
                errors.Add($"Rule '{kv.Key}' = {number} is above maximum {max}");
        }

        return errors.Count == 0 ? ValidationResult.Valid : ValidationResult.Failed(errors);
    }
}
