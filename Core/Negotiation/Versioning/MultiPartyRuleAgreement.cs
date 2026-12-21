using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;

namespace SpaceBattle.Lib.Negotiation.Versioning;

public interface IRuleAgreementSession : IRuleStartAdmission
{
    RuleVersion Current { get; }
    void UpdateSchema(RuleSet schema);
    bool ConfirmByParticipant(string participantId, int expectedVersion);
}

public sealed class MultiPartyRuleAgreement : IRuleAgreementSession
{
    private readonly RuleVersionManager _manager;
    private readonly object _gate = new();
    private readonly HashSet<string> _required = new(StringComparer.Ordinal);
    private readonly HashSet<string> _confirmed = new(StringComparer.Ordinal);

    public MultiPartyRuleAgreement(RuleSet schema, IRuleValidator validator, IEnumerable<string> requiredParticipants)
    {
        ArgumentNullException.ThrowIfNull(requiredParticipants);
        foreach (var participant in requiredParticipants)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(participant);
            if (!_required.Add(participant)) throw new ArgumentException("Duplicate participant.", nameof(requiredParticipants));
        }
        if (_required.Count == 0) throw new ArgumentException("At least one participant is required.", nameof(requiredParticipants));
        _manager = new RuleVersionManager(schema, validator);
    }

    public RuleVersion Current => _manager.Current;

    public RuleVersion RequireConfirmed(int expectedVersion) => _manager.RequireConfirmed(expectedVersion);

    public void WithConfirmed(int expectedVersion, Action<RuleVersion> activate)
    {
        lock (_gate) _manager.WithConfirmed(expectedVersion, activate);
    }

    public void UpdateSchema(RuleSet schema)
    {
        lock (_gate)
        {
            _manager.UpdateSchema(schema);
            _confirmed.Clear();
        }
    }

    public bool ConfirmByParticipant(string participantId, int expectedVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(participantId);
        lock (_gate)
        {
            _manager.EnsureMutationAllowed();
            if (!_required.Contains(participantId)) throw new ArgumentException("Unknown participant.", nameof(participantId));
            if (_manager.Current.Version != expectedVersion) throw new InvalidOperationException("Stale rules confirmation.");
            if (_confirmed.Add(participantId) && _confirmed.Count == _required.Count) _manager.Confirm(expectedVersion);
            return _manager.Current.IsConfirmed;
        }
    }
}