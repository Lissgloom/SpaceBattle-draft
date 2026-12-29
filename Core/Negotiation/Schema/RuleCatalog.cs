using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceBattle.Lib.Negotiation.Schema;

public sealed class RuleCatalog : IRuleCatalog
{
    private readonly Dictionary<string, RuleDefinition> _byKey = new(StringComparer.Ordinal);

    public int SchemaVersion { get; }
    public IReadOnlyCollection<RuleDefinition> All { get; }

    public RuleCatalog(int schemaVersion, IEnumerable<IRuleDefinitionSource> sources)
    {
        if (schemaVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion), "Schema version must be > 0");
        ArgumentNullException.ThrowIfNull(sources);

        SchemaVersion = schemaVersion;

        foreach (var definition in sources.SelectMany(s => s.Definitions))
        {
            ArgumentNullException.ThrowIfNull(definition);
            NegotiationGuard.RejectState(!Enum.IsDefined(definition.Kind), "Unknown rule kind.");
            var codec = definition.ValueCodec;
            RuleDefinition.RequireCompatible(definition.Kind, codec.TypeId, definition.Key);
            NegotiationGuard.RejectState(string.IsNullOrWhiteSpace(codec.TypeId), "Empty codec ID.");
            NegotiationGuard.RejectState(definition.Min is { } min && !double.IsFinite(min), "Invalid minimum.");
            NegotiationGuard.RejectState(definition.Max is { } max && !double.IsFinite(max), "Invalid maximum.");
            NegotiationGuard.RejectState(definition.Min > definition.Max, "Reversed bounds.");
            NegotiationGuard.RejectState(!codec.IsNumeric && (definition.Min.HasValue || definition.Max.HasValue),
                "Non-numeric bounds.");
            NegotiationGuard.RejectState(string.IsNullOrWhiteSpace(definition.Key),
                "Rule definition has an empty key.");
            var key = definition.Key;
            NegotiationGuard.RejectArgument(key == "SchemaVersion" || key != key.Trim() || key.StartsWith('#') || key.IndexOfAny(['=', '\r', '\n']) >= 0,
                $"Reserved or unparseable rule key '{key}'.", nameof(sources));
            NegotiationGuard.RejectState(!_byKey.TryAdd(definition.Key, definition),
                $"Duplicate rule definition '{definition.Key}'.");
        }

        All = _byKey.Values.OrderBy(d => d.Key, StringComparer.Ordinal).ToList().AsReadOnly();
    }

    public bool TryFind(string key, out RuleDefinition? definition) => _byKey.TryGetValue(key, out definition);
}
