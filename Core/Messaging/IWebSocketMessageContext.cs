namespace SpaceBattle.Lib;

public interface IWebSocketMessageContext
{
    System.Net.WebSockets.WebSocket Socket { get; }
    IMessageSerializer Serializer { get; }
    IAgentTurnCoordinator Coordinator { get; }
    int MaximumMessageBytes { get; }
    void Disconnected(Exception? exception);
}
