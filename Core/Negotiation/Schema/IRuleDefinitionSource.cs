using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

public interface IRuleDefinitionSource
{
    IEnumerable<RuleDefinition> Definitions { get; }
}


