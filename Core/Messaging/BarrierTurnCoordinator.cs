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
        var result = _destination.Handle(message);
        if (result == MessageHandlingResult.Accepted) _barrier.Record(message.Generation, message.AgentId);
        return result;
    }
}