using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace SpaceBattle.Lib.Negotiation.Schema;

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
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(kv.Key);
            kv.Value.RequireCodec(kv.Key);
            sorted.Add(kv.Key, kv.Value);
        }
        Values = new ReadOnlyDictionary<string, RuleValue>(sorted);
    }

    public bool TryGet(string key, out RuleValue value) => Values.TryGetValue(key, out value);

    public string ToCanonicalText()
    {
        var text = new StringBuilder("SpaceBattle.Rules/1;");
        AppendField(text, SchemaVersion.ToString(CultureInfo.InvariantCulture));
        foreach (var (key, value) in Values)
        {
            AppendField(text, key);
            AppendField(text, ((int)value.Kind).ToString(CultureInfo.InvariantCulture));
            AppendField(text, value.Codec.TypeId);
            AppendField(text, value.Codec.Format(value));
        }
        return text.ToString();
    }

    private static void AppendField(StringBuilder text, string value) =>
        text.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
}
