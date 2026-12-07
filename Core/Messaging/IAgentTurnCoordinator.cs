namespace SpaceBattle.Lib;
public interface IAgentTurnCoordinator { bool Accept(AgentActionMessage message); }

internal static class AgentTurnDiagnostics
{
    internal static MessageHandlingResult Handle(this IAgentTurnCoordinator coordinator, AgentActionMessage message) =>
        coordinator is IDiagnosticAgentTurnCoordinator diagnostic ? diagnostic.Handle(message) :
        coordinator.Accept(message) ? MessageHandlingResult.Accepted : MessageHandlingResult.RejectedByCoordinator;
}
