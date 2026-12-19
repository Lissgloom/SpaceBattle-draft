namespace SpaceBattle.Lib;

public sealed class MigrationHandoffCoordinator : IDiagnosticAgentTurnCoordinator
{
    private readonly object _gate = new();
    private readonly AgentMigrationBuffer _oldRoute;
    private readonly IAgentTurnCoordinator _destination;
    private IAgentTurnCoordinator _activeRoute;

    public MigrationHandoffCoordinator(IAgentTurnCoordinator source, IAgentTurnCoordinator destination,
        int capacity, TimeSpan ttl, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(destination);
        _oldRoute = new AgentMigrationBuffer(source, capacity);
        _oldRoute.BeginMigration(ttl, clock);
        _activeRoute = _oldRoute;
        _destination = destination;
    }

    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

    public MessageHandlingResult Handle(AgentActionMessage message)
    {
        lock (_gate) return _activeRoute.Handle(message);
    }

    public int CompleteMigration()
    {
        lock (_gate)
        {
            int accepted = _oldRoute.CompleteMigration(_destination);
            _activeRoute = _destination;
            return accepted;
        }
    }
}