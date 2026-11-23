using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Источник определений правил. Новые правила добавляются новым классом-источником (OCP).
public interface IRuleDefinitionSource
{
    IEnumerable<RuleDefinition> Definitions { get; }
}


