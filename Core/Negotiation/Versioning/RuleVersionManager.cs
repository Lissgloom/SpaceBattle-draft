using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleVersionManager : IRuleVersionManager, IRuleStartAdmission
{
    private readonly IRuleValidator _validator;
    private readonly object _gate = new();
    private RuleVersion _currentVersion;
    private bool _inCallback;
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
        NegotiationGuard.RejectState(current.Version != expectedVersion || !current.IsConfirmed,
            "Starting a game requires the current confirmed rules version.");
        return current;
    }
    public void WithConfirmed(int expectedVersion, Action<RuleVersion> activate)
    {
        ArgumentNullException.ThrowIfNull(activate);
        lock (_gate)
        {
            EnsureMutationAllowed();
            var confirmed = RequireConfirmed(expectedVersion);
            _inCallback = true;
            try { activate(confirmed); }
            finally { _inCallback = false; }
        }
    }
    internal void RequireEquivalent(RuleSet requested)
    {
        lock (_gate)
        {
            EnsureMutationAllowed();
            _inCallback = true;
            try
            {
                NegotiationGuard.RejectState(_currentVersion.Schema.ToCanonicalText() != requested.ToCanonicalText(),
                    "Different rules require Rules.Session.Create or a separate game Scope.");
            }
            finally { _inCallback = false; }
        }
    }
    internal void EnsureMutationAllowed()
    {
        NegotiationGuard.RejectState(_inCallback, "Cannot mutate rules during validation or activation.");
    }
    private void Validate(RuleSet schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        NegotiationGuard.RejectArgument(!_validator.Validate(schema).IsValid, "Invalid rules.", nameof(schema));
    }
    public void UpdateSchema(RuleSet newSchema)
    {
        lock (_gate)
        {
            EnsureMutationAllowed();
            _inCallback = true;
            try { Validate(newSchema); }
            finally { _inCallback = false; }
            _currentVersion = new RuleVersion(newSchema, checked(_currentVersion.Version + 1));
        }
    }
    public void Confirm(int expectedVersion)
    {
        lock (_gate)
        {
            EnsureMutationAllowed();
            NegotiationGuard.RejectState(expectedVersion != _currentVersion.Version, "Stale rules confirmation.");
            _currentVersion = new RuleVersion(_currentVersion.Schema, _currentVersion.Version, true);
        }
    }
}
