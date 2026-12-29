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

    [Theory]
    [InlineData(MessageHandlingResult.Accepted)]
    [InlineData(MessageHandlingResult.RejectedStaleGeneration)]
    [InlineData(MessageHandlingResult.RejectedDuplicate)]
    [InlineData(MessageHandlingResult.RejectedBufferFull)]
    [InlineData(MessageHandlingResult.RejectedQuarantineClosed)]
    [InlineData(MessageHandlingResult.RejectedByCoordinator)]
    public async Task DispatchReportsRouteOutcomeWithoutAborting(MessageHandlingResult expected)
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var route = new AgentTurnCoordinator(state, new Mock<IAgentActionRouter>().Object);
        var packet = new AgentActionMessage("game", "agent", 1, "Move", new Dictionary<string, System.Text.Json.JsonElement>());
        IAgentTurnCoordinator coordinator = route;
        switch (expected)
        {
            case MessageHandlingResult.RejectedStaleGeneration: state.Advance("game", 2); break;
            case MessageHandlingResult.RejectedDuplicate: Assert.True(route.Accept(packet)); break;
            case MessageHandlingResult.RejectedBufferFull:
                var buffer = new AgentMigrationBuffer(route, 1);
                buffer.BeginMigration();
                Assert.True(buffer.Accept(packet));
                coordinator = buffer;
                break;
            case MessageHandlingResult.RejectedQuarantineClosed:
                var oldRoute = new AgentMigrationBuffer(route, 1);
                var clock = new Mock<TimeProvider>();
                clock.SetupGet(x => x.TimestampFrequency).Returns(TimeSpan.TicksPerSecond);
                clock.SetupSequence(x => x.GetTimestamp()).Returns(0).Returns(2);
                oldRoute.BeginMigration(TimeSpan.FromTicks(1), clock.Object);
                coordinator = oldRoute;
                break;
            case MessageHandlingResult.RejectedByCoordinator:
                coordinator = new Mock<IAgentTurnCoordinator>().Object;
                break;
        }
        var bytes = new JsonMessageSerializer().Serialize(packet);
        var socket = new Mock<WebSocket>();
        socket.SetupSequence(x => x.State).Returns(WebSocketState.Open).Returns(WebSocketState.Closed);
        socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
            .Returns((ArraySegment<byte> buffer, CancellationToken _) =>
            {
                bytes.AsSpan().CopyTo(buffer.AsSpan());
                return Task.FromResult(new WebSocketReceiveResult(bytes.Length, WebSocketMessageType.Text, true));
            });
        var context = Context(socket);
        context.SetupGet(x => x.Coordinator).Returns(coordinator);
        var observer = new Mock<IMessageHandlingObserver>(MockBehavior.Strict);
        observer.Setup(x => x.Report(expected));
        await new WebSocketMessageHandler(context.Object, observer.Object).RunAsync(CancellationToken.None);
        observer.Verify(x => x.Report(expected), Times.Once);
        socket.Verify(x => x.Abort(), Times.Never);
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
        var observer = new Mock<IMessageHandlingObserver>();
        await new WebSocketMessageHandler(context.Object, observer.Object).RunAsync(CancellationToken.None);
        observer.Verify(x => x.Report(MessageHandlingResult.RejectedInvalidPayload), Times.Once);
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
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"CommandKey\":\"Move\",\"Arguments\":{}}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":1}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":1,\"CommandKey\":\"Move\"}")]
    public async Task IncompleteDtoIsRejectedBeforeRouting(string json)
    {
        await AssertRejectedBeforeRouting<System.Text.Json.JsonException>(json);
    }

    [Theory]
    [InlineData("{\"GameId\":null,\"AgentId\":\"agent\",\"Generation\":1,\"CommandKey\":\"Move\",\"Arguments\":{}}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\" \",\"Generation\":1,\"CommandKey\":\"Move\",\"Arguments\":{}}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":-1,\"CommandKey\":\"Move\",\"Arguments\":{}}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":1,\"CommandKey\":\"\",\"Arguments\":{}}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":1,\"CommandKey\":\"Move\",\"Arguments\":null}")]
    public Task InvalidDtoIsRejectedBeforeRouting(string json) => AssertRejectedBeforeRouting<InvalidDataException>(json);

    private async Task AssertRejectedBeforeRouting<T>(string json) where T : Exception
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
        context.Verify(x => x.Disconnected(It.IsAny<T>()), Times.Once);
    }

    [Theory]
    [InlineData("{\"id\":1,\"id\":2}")]
    [InlineData("{\"nested\":[{\"id\":1,\"id\":2}]}")]
    [InlineData("{\"GameId\":\"game\",\"AgentId\":\"agent\",\"Generation\":\"1\",\"CommandKey\":\"Move\",\"Arguments\":{}}")]
    public void SerializerRejectsAmbiguousOrIllTypedJson(string json) =>
        Assert.Throws<System.Text.Json.JsonException>(() => new JsonMessageSerializer()
            .Deserialize<AgentActionMessage>(System.Text.Encoding.UTF8.GetBytes(json)));

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AuthorizationFailureIsReportedSeparatelyFromProtocolFailure(bool observe, bool observerFails)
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
        var observer = observe ? new Mock<IMessageHandlingObserver>() : null;
        if (observerFails)
            observer!.Setup(x => x.Report(MessageHandlingResult.RejectedUnauthorized)).Throws(new InvalidOperationException("Observer unavailable."));
        await new WebSocketMessageHandler(context.Object, observer?.Object).RunAsync(CancellationToken.None);
        observer?.Verify(x => x.Report(MessageHandlingResult.RejectedUnauthorized), Times.Once);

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