using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class RequiredRulesValidator : IRuleValidator
{
    private readonly IRuleCatalog _catalog;

    public RequiredRulesValidator(IRuleCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public ValidationResult Validate(RuleSet ruleSet)
    {
        var errors = new List<string>();
        foreach (var definition in _catalog.All)
        {
            if (definition.Required && !ruleSet.Values.ContainsKey(definition.Key))
                errors.Add($"Required rule '{definition.Key}' is missing");
        }

        return errors.Count == 0 ? ValidationResult.Valid : ValidationResult.Failed(errors);
    }
}


