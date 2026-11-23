using System;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Versioning
{
    public sealed class RuleVersionManager : IRuleVersionManager
    {
        private RuleVersion _currentVersion;

        public RuleVersionManager(RuleSet initialSchema)
        {
            _currentVersion = new RuleVersion(initialSchema);
        }

        public RuleVersion Current => _currentVersion;

        public void UpdateSchema(RuleSet newSchema)
        {
            _currentVersion = new RuleVersion(newSchema);
            _currentVersion.IncrementVersion();
        }

        public void ConfirmCurrent()
        {
            _currentVersion.Confirm();
        }
    }
}

