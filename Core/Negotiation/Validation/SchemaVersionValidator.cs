using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class SchemaVersionValidator : IRuleValidator
{
    private readonly IRuleCatalog _catalog;

    public SchemaVersionValidator(IRuleCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public ValidationResult Validate(RuleSet ruleSet) =>
        ruleSet.SchemaVersion == _catalog.SchemaVersion
            ? ValidationResult.Valid
            : ValidationResult.Failed(new[]
            {
                $"Unsupported schema version {ruleSet.SchemaVersion}, expected {_catalog.SchemaVersion}"
            });
}


