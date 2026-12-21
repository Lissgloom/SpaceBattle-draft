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
        if (sources is null)
            throw new ArgumentNullException(nameof(sources));

        SchemaVersion = schemaVersion;

        foreach (var definition in sources.SelectMany(s => s.Definitions))
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (!Enum.IsDefined(definition.Kind)) throw new InvalidOperationException("Unknown rule kind.");
            var codec = definition.ValueCodec;
            if (string.IsNullOrWhiteSpace(codec.TypeId)) throw new InvalidOperationException("Empty codec ID.");
            if (definition.Min is { } min && !double.IsFinite(min)) throw new InvalidOperationException("Invalid minimum.");
            if (definition.Max is { } max && !double.IsFinite(max)) throw new InvalidOperationException("Invalid maximum.");
            if (definition.Min > definition.Max) throw new InvalidOperationException("Reversed bounds.");
            if (!codec.IsNumeric && (definition.Min.HasValue || definition.Max.HasValue)) throw new InvalidOperationException("Non-numeric bounds.");
            if (string.IsNullOrWhiteSpace(definition.Key))
                throw new InvalidOperationException("Rule definition has an empty key.");
            var key = definition.Key;
            if (key == "SchemaVersion" || key != key.Trim() || key.StartsWith('#') || key.IndexOfAny(['=', '\r', '\n']) >= 0)
                throw new ArgumentException($"Reserved or unparseable rule key '{key}'.", nameof(sources));
            if (!_byKey.TryAdd(definition.Key, definition))
                throw new InvalidOperationException($"Duplicate rule definition '{definition.Key}'.");
        }

        All = _byKey.Values.OrderBy(d => d.Key, StringComparer.Ordinal).ToList().AsReadOnly();
    }

    public bool TryFind(string key, out RuleDefinition? definition) => _byKey.TryGetValue(key, out definition);
}
