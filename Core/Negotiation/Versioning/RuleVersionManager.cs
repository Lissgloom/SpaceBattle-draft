using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleVersionManager : IRuleVersionManager
{
    private readonly IRuleValidator _validator;
    private RuleVersion _currentVersion;
    public RuleVersionManager(RuleSet initialSchema, IRuleValidator validator)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        Validate(initialSchema);
        _currentVersion = new RuleVersion(initialSchema);
    }
    public RuleVersion Current => _currentVersion;
    private void Validate(RuleSet schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        if (!_validator.Validate(schema).IsValid) throw new ArgumentException("Invalid rules.", nameof(schema));
    }
    public void UpdateSchema(RuleSet newSchema)
    {
        Validate(newSchema);
        _currentVersion = new RuleVersion(newSchema, checked(_currentVersion.Version + 1));
    }
    public void Confirm(int expectedVersion)
    {
        if (expectedVersion != Current.Version) throw new InvalidOperationException("Stale rules confirmation.");
        _currentVersion = new RuleVersion(Current.Schema, Current.Version, true);
    }
}
