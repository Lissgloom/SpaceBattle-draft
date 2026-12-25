namespace SpaceBattle.Lib;

public sealed class MigrationHandoffCoordinator : IDiagnosticAgentTurnCoordinator
{
    private readonly object _gate = new();
    private readonly AgentMigrationBuffer _oldRoute;
    private readonly IAgentTurnCoordinator _destination;
    private bool _switched;

    public MigrationHandoffCoordinator(IAgentTurnCoordinator source, IAgentTurnCoordinator destination,
        int capacity, TimeSpan ttl, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(destination);
        _oldRoute = new AgentMigrationBuffer(source, capacity);
        _oldRoute.BeginMigration(ttl, clock);
        _destination = destination;
    }

    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

    public MessageHandlingResult Handle(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var snapshot = message.Snapshot();
        lock (_gate) return _switched ? _destination.Handle(snapshot) : _oldRoute.HandleSnapshot(snapshot);
    }

    public int CompleteMigration()
    {
        MessagingGuard.EnsureState(CompleteMigration(out var accepted), "Replay destination unavailable.");
        return accepted;
    }

    public bool CompleteMigration(out int accepted)
    {
        lock (_gate)
        {
            _switched = _oldRoute.CompleteMigration(_destination, out accepted);
            return _switched;
        }
    }
}
