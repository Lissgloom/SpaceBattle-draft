using System.Net.WebSockets;
using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class WebSocketBoundaryTests
{
    [Fact]
    public void GenerationStateRejectsNegativeAndUnknownGameIsNotCurrent()
    {
        var state = new GameGenerationState();
        Assert.Throws<ArgumentOutOfRangeException>(() => state.Advance("game", -1));
        Assert.False(state.IsCurrent("unknown", 0));
        state.Advance("game", 0);
        Assert.True(state.IsCurrent("game", 0));
    }

    private Mock<IWebSocketMessageContext> Context(Mock<WebSocket> socket)
    {
        var context = new Mock<IWebSocketMessageContext>();
        context.SetupGet(x => x.Socket).Returns(socket.Object);
        context.SetupGet(x => x.MaximumMessageBytes).Returns(128);
        context.SetupGet(x => x.Serializer).Returns(new JsonMessageSerializer());
        return context;
    }

    [Fact]
    public async Task CloseReceivedSendsCloseOutput()
    {
        var socket = new Mock<WebSocket>();
        socket.SetupSequence(x => x.State).Returns(WebSocketState.Open).Returns(WebSocketState.CloseReceived);
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));
        socket.Setup(x => x.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None)).Returns(Task.CompletedTask);
        var context = Context(socket);
        await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None);
        socket.Verify(x => x.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None), Times.Once);
        context.Verify(x => x.Disconnected(null), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidPayloadAbortsSocket(bool binary)
    {
        var socket = new Mock<WebSocket>();
        socket.SetupGet(x => x.State).Returns(WebSocketState.Open);
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WebSocketReceiveResult(0, binary ? WebSocketMessageType.Binary : WebSocketMessageType.Text, true));
        var context = Context(socket);
        await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None);
        socket.Verify(x => x.Abort(), Times.Once);
        context.Verify(x => x.Disconnected(It.Is<Exception>(e => binary ? e is InvalidDataException : e is System.Text.Json.JsonException)), Times.Once);
    }

    [Fact]
    public async Task CancellationDuringReceivePropagatesAndGateIsReleased()
    {
        using var cancellation = new CancellationTokenSource();
        var socket = new Mock<WebSocket>();
        socket.SetupGet(x => x.State).Returns(WebSocketState.Open);
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
            .Returns(() => { cancellation.Cancel(); return Task.FromCanceled<WebSocketReceiveResult>(cancellation.Token); });
        var context = Context(socket);
        var handler = new WebSocketMessageHandler(context.Object);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.RunAsync(cancellation.Token));
        socket.SetupGet(x => x.State).Returns(WebSocketState.Closed);
        await handler.RunAsync(CancellationToken.None);
        context.Verify(x => x.Disconnected(It.IsAny<Exception>()), Times.Never);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"GameId\":\"game\"}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":-1}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":1}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":1,\"CommandKey\":\"Move\"}")]
    public async Task IncompleteDtoIsRejectedBeforeRouting(string json)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        var socket = new Mock<WebSocket>();
        socket.SetupGet(x => x.State).Returns(WebSocketState.Open);
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
            .Returns((ArraySegment<byte> buffer, CancellationToken _) =>
            {
                bytes.AsSpan().CopyTo(buffer.AsSpan());
                return Task.FromResult(new WebSocketReceiveResult(bytes.Length, WebSocketMessageType.Text, true));
            });
        var context = Context(socket);
        await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None);
        context.VerifyGet(x => x.Coordinator, Times.Never);
        socket.Verify(x => x.Abort(), Times.Once);
        context.Verify(x => x.Disconnected(It.IsAny<InvalidDataException>()), Times.Once);
    }

    [Fact]
    public async Task AuthorizationFailureIsReportedSeparatelyFromProtocolFailure()
    {
        var message = new AgentActionMessage("game", "agent", 1, "Move", new Dictionary<string, System.Text.Json.JsonElement>());
        var bytes = new JsonMessageSerializer().Serialize(message);
        var socket = new Mock<WebSocket>();
        socket.SetupGet(x => x.State).Returns(WebSocketState.Open);
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
            .Returns((ArraySegment<byte> buffer, CancellationToken _) =>
            {
                bytes.AsSpan().CopyTo(buffer.AsSpan());
                return Task.FromResult(new WebSocketReceiveResult(bytes.Length, WebSocketMessageType.Text, true));
            });
        var failure = new UnauthorizedAccessException();
        var coordinator = new Mock<IAgentTurnCoordinator>();
        coordinator.Setup(x => x.Accept(It.IsAny<AgentActionMessage>())).Throws(failure);
        var context = Context(socket);
        context.SetupGet(x => x.Coordinator).Returns(coordinator.Object);
        await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None);

        socket.Verify(x => x.Abort(), Times.Once);
        context.Verify(x => x.Disconnected(failure), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidLimitThrows(int limit)
    {
        var context = Context(new Mock<WebSocket>());
        context.SetupGet(x => x.MaximumMessageBytes).Returns(limit);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TransportFailureIsReported(bool disposed)
    {
        var socket = new Mock<WebSocket>();
        socket.SetupGet(x => x.State).Returns(WebSocketState.Open);
        Exception error = disposed ? new ObjectDisposedException("socket") : new IOException("connection");
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>())).ThrowsAsync(error);
        var context = Context(socket);
        await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None);
        context.Verify(x => x.Disconnected(error), Times.Once);
    }
}