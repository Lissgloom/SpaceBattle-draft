using System;
using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class RangeValidator : IRuleValidator
{
    private readonly IRuleCatalog _catalog;

    public RangeValidator(IRuleCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    private static int Compare(RuleValue value, double bound)
    {
        var comparison = value.Number.CompareTo(bound);
        if (comparison != 0 || value.IntegerNumber is not long exact) return comparison;
        return ((Int128)exact).CompareTo((Int128)bound);
    }

    public ValidationResult Validate(RuleSet ruleSet)
    {
        var errors = new List<string>();
        foreach (var kv in ruleSet.Values)
        {
            if (!_catalog.TryFind(kv.Key, out var definition) || definition is null)
                continue;
            if (!definition.ValueCodec.IsNumeric || kv.Value.Kind != definition.Kind ||
                kv.Value.Codec.TypeId != definition.ValueCodec.TypeId)
                continue;

            var number = kv.Value.Number;
            if (!double.IsFinite(number))
            {
                errors.Add($"Rule '{kv.Key}' must be a finite number");
                continue;
            }

            if (definition.Kind == RuleKind.Integer && kv.Value.IntegerNumber is null &&
                (number != Math.Round(number) || number < long.MinValue || number >= 9223372036854775808d))
                errors.Add($"Rule '{kv.Key}' must be an integer");

            if (definition.Min is { } min && Compare(kv.Value, min) < 0)
                errors.Add($"Rule '{kv.Key}' = {kv.Value} is below minimum {min}");
            if (definition.Max is { } max && Compare(kv.Value, max) > 0)
                errors.Add($"Rule '{kv.Key}' = {kv.Value} is above maximum {max}");
        }

        return errors.Count == 0 ? ValidationResult.Valid : ValidationResult.Failed(errors);
    }
}
