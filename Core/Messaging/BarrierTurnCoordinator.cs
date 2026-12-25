namespace SpaceBattle.Lib;

public sealed class BarrierTurnCoordinator : IDiagnosticAgentTurnCoordinator
{
    private readonly IAgentTurnCoordinator _destination;
    private readonly AgentResponseBarrier _barrier;

    public BarrierTurnCoordinator(IAgentTurnCoordinator destination, AgentResponseBarrier barrier)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(barrier);
        _destination = destination;
        _barrier = barrier;
    }

    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

    public MessageHandlingResult Handle(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!StringComparer.Ordinal.Equals(_barrier.GameId, message.GameId)) return MessageHandlingResult.RejectedByCoordinator;
        if (!_barrier.TryReserve(message.Generation, message.AgentId)) return MessageHandlingResult.RejectedByCoordinator;
        var accepted = false;
        try
        {
            var result = _destination.Handle(message, MessageHandlingResult.RejectedTemporarily);
            accepted = result == MessageHandlingResult.Accepted;
            return result;
        }
        finally { _barrier.Complete(message.AgentId, accepted); }
    }
}
