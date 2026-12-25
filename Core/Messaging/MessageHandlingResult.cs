namespace SpaceBattle.Lib;

public enum MessageHandlingResult
{
    Accepted,
    RejectedStaleGeneration,
    RejectedDuplicate,
    RejectedBufferFull,
    RejectedQuarantineClosed,
    RejectedInvalidPayload,
    RejectedUnauthorized,
    RejectedByCoordinator,
    RejectedTemporarily
}

public interface IDiagnosticAgentTurnCoordinator : IAgentTurnCoordinator
{
    MessageHandlingResult Handle(AgentActionMessage message);
}

public interface IMessageHandlingObserver
{
    void Report(MessageHandlingResult result);
}
