using System;
using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Builder: пошаговая сборка RuleSet.
public sealed class RuleSetBuilder
{
    private readonly Dictionary<string, RuleValue> _values = new(StringComparer.Ordinal);

    public RuleSetBuilder With(string key, RuleValue value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key must not be empty", nameof(key));

        _values[key] = value;
        return this;
    }

    public RuleSet Build(int schemaVersion) => new(schemaVersion, _values);
}


