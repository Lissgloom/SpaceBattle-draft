using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class StandardValidatorsSource : IRuleValidatorSource
{
    public IEnumerable<IRuleValidator> Create(IRuleCatalog catalog)
    {
        yield return new SchemaVersionValidator(catalog);
        yield return new KnownRulesValidator(catalog);
        yield return new RequiredRulesValidator(catalog);
        yield return new RangeValidator(catalog);
        yield return new WeaponRequiredValidator();
    }
}


