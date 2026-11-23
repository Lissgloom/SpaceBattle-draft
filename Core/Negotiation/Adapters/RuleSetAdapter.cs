using System;
using System.Linq;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib;

namespace SpaceBattle.Lib.Negotiation.Adapters
{
    public sealed class RuleSetAdapter : IGameItem
    {
        private readonly RuleSet _ruleSet;

        public RuleSetAdapter(RuleSet ruleSet)
        {
            _ruleSet = ruleSet ?? throw new ArgumentNullException(nameof(ruleSet));
        }

        public object GetProperty(string key)
        {
            if (key == "SchemaVersion") return _ruleSet.SchemaVersion;
            if (_ruleSet.TryGet(key, out var value)) return value;
            throw new KeyNotFoundException($"Unknown rule property: {key}");
        }

        public void SetProperty(string key, object value)
        {
            throw new NotSupportedException("RuleSet is immutable by design. Use RuleSetBuilder.");
        }
    }
}
