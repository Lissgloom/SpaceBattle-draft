namespace SpaceBattle.Lib;

public sealed class AgentTurnCoordinator : IDiagnosticAgentTurnCoordinator
{
    private readonly IGenerationValidator _validator;
    private readonly IAgentActionRouter _router;
    private readonly HashSet<(string Game, string Agent)> _accepted = [];
    private readonly Dictionary<string, long> _turns = new(StringComparer.Ordinal);
    public AgentTurnCoordinator(IGenerationValidator validator, IAgentActionRouter router) { ArgumentNullException.ThrowIfNull(validator); ArgumentNullException.ThrowIfNull(router); _validator = validator; _router = router; }
    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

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
        if (!_turns.TryGetValue(message.GameId, out var previous) || previous != message.Generation)
        {
            _accepted.RemoveWhere(key => key.Game == message.GameId);
            _turns[message.GameId] = message.Generation;
        }
        var key = (message.GameId, message.AgentId);
        if (!_accepted.Add(key)) return MessageHandlingResult.RejectedDuplicate;
        try { _router.Route(message); } catch { _accepted.Remove(key); throw; }
        return MessageHandlingResult.Accepted;
    }
}
