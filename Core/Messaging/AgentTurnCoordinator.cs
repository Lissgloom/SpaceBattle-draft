namespace SpaceBattle.Lib;

public sealed class AgentTurnCoordinator : IAgentTurnCoordinator
{
    private readonly IGenerationValidator _validator;
    private readonly IAgentActionRouter _router;
    private readonly HashSet<(string Game, string Agent)> _accepted = [];
    private readonly Dictionary<string, long> _turns = new(StringComparer.Ordinal);
    public AgentTurnCoordinator(IGenerationValidator validator, IAgentActionRouter router) { ArgumentNullException.ThrowIfNull(validator); ArgumentNullException.ThrowIfNull(router); _validator = validator; _router = router; }
    public bool Accept(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message); ArgumentException.ThrowIfNullOrWhiteSpace(message.GameId); ArgumentException.ThrowIfNullOrWhiteSpace(message.AgentId); ArgumentException.ThrowIfNullOrWhiteSpace(message.CommandKey); ArgumentNullException.ThrowIfNull(message.Arguments);
        return _validator.RunIfCurrent(message.GameId, message.Generation, () => RouteOnce(message));
    }

    private bool RouteOnce(AgentActionMessage message)
    {
        if (!_turns.TryGetValue(message.GameId, out var previous) || previous != message.Generation)
        {
            _accepted.RemoveWhere(key => key.Game == message.GameId);
            _turns[message.GameId] = message.Generation;
        }
        var key = (message.GameId, message.AgentId);
        if (!_accepted.Add(key)) return false;
        try { _router.Route(message); } catch { _accepted.Remove(key); throw; }
        return true;
    }
}
