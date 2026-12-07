using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

public interface IRuleCatalog
{
    int SchemaVersion { get; }
    IReadOnlyCollection<RuleDefinition> All { get; }
    bool TryFind(string key, out RuleDefinition? definition);
}


