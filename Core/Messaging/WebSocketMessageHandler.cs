namespace SpaceBattle.Lib;

public sealed class WebSocketMessageHandler
{
    private readonly IWebSocketMessageContext _context;
    private readonly IMessageHandlingObserver? _observer;
    private readonly SemaphoreSlim _receiveGate = new(1, 1);
    public WebSocketMessageHandler(IWebSocketMessageContext context, IMessageHandlingObserver? observer = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _observer = observer;
    }
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await _receiveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_context.MaximumMessageBytes <= 0) throw new ArgumentOutOfRangeException("MaximumMessageBytes");
            var buffer = new byte[Math.Min(4096, _context.MaximumMessageBytes)];
            while (_context.Socket.State == System.Net.WebSockets.WebSocketState.Open)
            {
                using var payload = new MemoryStream();
                System.Net.WebSockets.WebSocketReceiveResult frame;
                do
                {
                    frame = await _context.Socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken).ConfigureAwait(false);
                    if (frame.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) { if (_context.Socket.State == System.Net.WebSockets.WebSocketState.CloseReceived) await _context.Socket.CloseOutputAsync(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, "Closed", cancellationToken).ConfigureAwait(false); _context.Disconnected(null); return; }
                    if (frame.MessageType != System.Net.WebSockets.WebSocketMessageType.Text) throw new System.IO.InvalidDataException("Only JSON text messages are allowed.");
                    if (payload.Length + frame.Count > _context.MaximumMessageBytes) throw new System.IO.InvalidDataException("Message too large.");
                    payload.Write(buffer, 0, frame.Count);
                } while (!frame.EndOfMessage);
                var message = _context.Serializer.Deserialize<AgentActionMessage>(payload.ToArray());
                if (string.IsNullOrWhiteSpace(message.GameId) || string.IsNullOrWhiteSpace(message.AgentId) ||
                    message.Generation < 0 || string.IsNullOrWhiteSpace(message.CommandKey) || message.Arguments is null)
                    throw new InvalidDataException("Required action fields are missing or invalid.");
                var result = _context.Coordinator.Handle(message);
                Report(result);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (UnauthorizedAccessException ex)
        {
            Report(MessageHandlingResult.RejectedUnauthorized);
            _context.Socket.Abort();
            _context.Disconnected(ex);
        }
        catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException)
        {
            Report(MessageHandlingResult.RejectedInvalidPayload);
            _context.Socket.Abort();
            _context.Disconnected(ex);
        }
        catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException or System.Net.Sockets.SocketException or IOException or ObjectDisposedException) { _context.Disconnected(ex); }
        finally { _receiveGate.Release(); }
    }

    private void Report(MessageHandlingResult result)
    {
        try { _observer?.Report(result); }
        catch (Exception) { }
    }
}
