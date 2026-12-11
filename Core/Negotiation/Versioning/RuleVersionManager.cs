using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleVersionManager : IRuleVersionManager, IRuleStartAdmission
{
    private readonly IRuleValidator _validator;
    private readonly object _gate = new();
    private RuleVersion _currentVersion;
    public RuleVersionManager(RuleSet initialSchema, IRuleValidator validator)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        Validate(initialSchema);
        _currentVersion = new RuleVersion(initialSchema);
    }
    public RuleVersion Current { get { lock (_gate) return _currentVersion; } }
    public RuleVersion RequireConfirmed(int expectedVersion)
    {
        var current = Current;
        if (current.Version != expectedVersion || !current.IsConfirmed)
            throw new InvalidOperationException("Starting a game requires the current confirmed rules version.");
        return current;
    }
    public void WithConfirmed(int expectedVersion, Action<RuleVersion> activate)
    {
        ArgumentNullException.ThrowIfNull(activate);
        lock (_gate) activate(RequireConfirmed(expectedVersion));
    }
    private void Validate(RuleSet schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        if (!_validator.Validate(schema).IsValid) throw new ArgumentException("Invalid rules.", nameof(schema));
    }
    public void UpdateSchema(RuleSet newSchema)
    {
        lock (_gate)
        {
            Validate(newSchema);
            _currentVersion = new RuleVersion(newSchema, checked(_currentVersion.Version + 1));
        }
    }
    public void Confirm(int expectedVersion)
    {
        lock (_gate)
        {
            if (expectedVersion != _currentVersion.Version) throw new InvalidOperationException("Stale rules confirmation.");
            _currentVersion = new RuleVersion(_currentVersion.Schema, _currentVersion.Version, true);
        }
    }
}
