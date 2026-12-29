using System;
using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib;

namespace SpaceBattle.Lib.Negotiation.Adapters
{
    public sealed class RuleSetAdapter : IReadOnlyGameItem
    {
        private readonly RuleSet _ruleSet;
        private readonly IReadOnlyDictionary<string, Func<RuleSet, object>> _getters =
            new Dictionary<string, Func<RuleSet, object>>(StringComparer.Ordinal)
            {
                ["SchemaVersion"] = rules => rules.SchemaVersion
            };

        public RuleSetAdapter(RuleSet ruleSet)
        {
            _ruleSet = ruleSet ?? throw new ArgumentNullException(nameof(ruleSet));
        }

        public object GetProperty(string key) =>
            _getters.GetValueOrDefault(key)?.Invoke(_ruleSet) ?? ReadRule(key);

        private RuleValue ReadRule(string key)
        {
            if (_ruleSet.TryGet(key, out var value)) return value;
            throw new KeyNotFoundException($"Unknown rule property: {key}");
        }

    }
}
