namespace SpaceBattle.Lib;

public sealed class AgentTurnCoordinator : IDiagnosticAgentTurnCoordinator
{
    private readonly IGenerationValidator _validator;
    private readonly IAgentActionRouter _router;
    private readonly object _gate = new();
    private readonly Dictionary<string, Turn> _turns = new(StringComparer.Ordinal);
    public AgentTurnCoordinator(IGenerationValidator validator, IAgentActionRouter router) { ArgumentNullException.ThrowIfNull(validator); ArgumentNullException.ThrowIfNull(router); _validator = validator; _router = router; }
    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

    public int TrackedGameCount { get { lock (_gate) return _turns.Count; } }

    public bool Remove(string gameId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        lock (_gate) return _turns.Remove(gameId);
    }

    public MessageHandlingResult Handle(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message); ArgumentException.ThrowIfNullOrWhiteSpace(message.GameId); ArgumentException.ThrowIfNullOrWhiteSpace(message.AgentId); ArgumentException.ThrowIfNullOrWhiteSpace(message.CommandKey); ArgumentNullException.ThrowIfNull(message.Arguments);
        var result = MessageHandlingResult.RejectedStaleGeneration;
        _validator.RunIfCurrent(message.GameId, message.Generation, () =>
        {
            result = RouteOnce(message);
            return result == MessageHandlingResult.Accepted;
        });
        return result;
    }

    private MessageHandlingResult RouteOnce(AgentActionMessage message)
    {
        Turn turn;
        lock (_gate)
        {
            if (!_turns.TryGetValue(message.GameId, out turn!) || turn.Generation != message.Generation)
                _turns[message.GameId] = turn = new Turn(message.Generation);
            if (!turn.Agents.Add(message.AgentId)) return MessageHandlingResult.RejectedDuplicate;
        }
        try { _router.Route(message); }
        catch
        {
            lock (_gate) turn.Agents.Remove(message.AgentId);
            throw;
        }
        return MessageHandlingResult.Accepted;
    }

    private sealed record Turn(long Generation)
    {
        public HashSet<string> Agents { get; } = new(StringComparer.Ordinal);
    }
}
