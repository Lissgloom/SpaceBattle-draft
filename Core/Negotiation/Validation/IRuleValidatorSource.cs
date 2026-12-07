using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public interface IRuleValidatorSource
{
    IEnumerable<IRuleValidator> Create(IRuleCatalog catalog);
}


