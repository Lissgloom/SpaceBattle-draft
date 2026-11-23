using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Реестр допустимых правил с версией схемы.
public interface IRuleCatalog
{
    int SchemaVersion { get; }
    IReadOnlyCollection<RuleDefinition> All { get; }
    bool TryFind(string key, out RuleDefinition? definition);
}


