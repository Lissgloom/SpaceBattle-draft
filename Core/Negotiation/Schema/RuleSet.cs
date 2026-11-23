using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Неизменяемый набор правил. Порядок ключей фиксирован (Ordinal), поэтому каноническая запись детерминирована.
public sealed class RuleSet
{
    public int SchemaVersion { get; }
    public IReadOnlyDictionary<string, RuleValue> Values { get; }

    public RuleSet(int schemaVersion, IEnumerable<KeyValuePair<string, RuleValue>> values)
    {
        if (values is null)
            throw new ArgumentNullException(nameof(values));

        SchemaVersion = schemaVersion;
        var sorted = new SortedDictionary<string, RuleValue>(StringComparer.Ordinal);
        foreach (var kv in values)
            sorted[kv.Key] = kv.Value;
        Values = new ReadOnlyDictionary<string, RuleValue>(sorted);
    }

    public bool TryGet(string key, out RuleValue value) => Values.TryGetValue(key, out value);

    // Каноническая запись: "Key=value" по одной на строку, в порядке ключей. Основа для сравнения версий.
    public string ToCanonicalText() =>
        "SchemaVersion=" + SchemaVersion + "\n" + string.Join("\n", Values.Select(kv => $"{kv.Key}={kv.Value}"));
}
