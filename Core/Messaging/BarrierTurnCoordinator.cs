namespace SpaceBattle.Lib;

// Install downstream of the migration buffer so that buffered packets do not count as replies.
public sealed class BarrierTurnCoordinator : IAgentTurnCoordinator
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

    public bool Accept(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!_destination.Accept(message)) return false;
        _barrier.Record(message.Generation, message.AgentId);
        return true;
    }
}