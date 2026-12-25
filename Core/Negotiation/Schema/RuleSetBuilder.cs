using System;
using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

public sealed class RuleSetBuilder
{
    private readonly Dictionary<string, RuleValue> _values = new(StringComparer.Ordinal);

    public RuleSetBuilder With(string key, RuleValue value)
    {
        NegotiationGuard.RejectArgument(string.IsNullOrWhiteSpace(key), "Key must not be empty", nameof(key));

        value.EnsureCanonicalizable(key);
        _values[key] = value;
        return this;
    }

    public RuleSet Build(int schemaVersion) => new(schemaVersion, _values);
}
