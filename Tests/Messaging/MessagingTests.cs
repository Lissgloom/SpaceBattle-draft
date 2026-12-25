using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

using System.Text;
using System.Text.Json;
using System.Net.WebSockets;
using System.Net.Sockets;
public class MessagingTests : IocFixture
{
    [Fact]
    public void RegistrarRejectsMalformedArgumentsBeforeResolvingHostDependencies()
    {
        new RegisterMessagingDependenciesCommand().Execute();
        foreach (var key in new[] { "Messaging.Serializer", "Messaging.GenerationState.Create", "Messaging.Coordinator", "Messaging.Handler" })
            Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<object>(key, 1, 2)).ParamName);
        Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Messaging.Handler", (object)null!)).ParamName);
        var source = new object();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IWebSocketMessageContext", args =>
        {
            Assert.Same(source, Assert.Single(args));
            return new Mock<IWebSocketMessageContext>().Object;
        }).Execute();
        Assert.IsType<WebSocketMessageHandler>(IoC.Resolve<object>("Messaging.Handler", source));
        Assert.IsType<GameGenerationState>(IoC.Resolve<object>("Messaging.GenerationState.Create"));

        var frozen = IoC.Resolve<Scope>("Scopes.New");
        frozen.Freeze();
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Throws<InvalidOperationException>(new RegisterMessagingDependenciesCommand().Execute);
            Assert.False(frozen.ContainsLocalKey("Messaging.Serializer"));
        }), frozen).Execute();
    }
    private static AgentActionMessage Message(long generation = 1) => new("game", "agent", generation, "Commands.Move", new Dictionary<string, JsonElement>());
    [Fact] public void JsonRoundtripWithoutBinaries() { var serializer = new JsonMessageSerializer(); var bytes = serializer.Serialize(Message()); Assert.StartsWith("{", Encoding.UTF8.GetString(bytes)); Assert.Equal("Commands.Move", serializer.Deserialize<AgentActionMessage>(bytes).CommandKey); var snapshot = new GameStateSnapshot("game", 1, new Dictionary<string, IReadOnlyDictionary<string, JsonElement>>()); Assert.Equal(snapshot.GameId, serializer.Deserialize<GameStateSnapshot>(serializer.Serialize(snapshot)).GameId); Assert.Throws<JsonException>(() => serializer.Deserialize<AgentActionMessage>(Encoding.UTF8.GetBytes("null"))); Assert.Throws<JsonException>(() => serializer.Deserialize<AgentActionMessage>(Encoding.UTF8.GetBytes("bad"))); }
    [Fact] public void StaleAndDuplicateTurnsAreRejected() { var state = new GameGenerationState(); state.Advance("game", 1); var router = new Mock<IAgentActionRouter>(); var coordinator = new AgentTurnCoordinator(state, router.Object); Assert.False(coordinator.Accept(Message(0))); Assert.True(coordinator.Accept(Message())); Assert.False(coordinator.Accept(Message())); state.Advance("game", 2); Assert.True(coordinator.Accept(Message(2))); Assert.Throws<InvalidOperationException>(() => state.Advance("game", 2)); router.Verify(x => x.Route(It.IsAny<AgentActionMessage>()), Times.Exactly(2)); }
    [Fact] public void FailedRoutingMayBeRetried() { var state = new GameGenerationState(); state.Advance("game", 1); var router = new Mock<IAgentActionRouter>(); router.SetupSequence(x => x.Route(It.IsAny<AgentActionMessage>())).Throws<InvalidOperationException>().Pass(); var coordinator = new AgentTurnCoordinator(state, router.Object); Assert.Throws<InvalidOperationException>(() => coordinator.Accept(Message())); Assert.True(coordinator.Accept(Message())); }
    [Fact] public void ConstructorsRejectNull() { Assert.Throws<ArgumentNullException>(() => new WebSocketMessageHandler(null!)); Assert.Throws<ArgumentNullException>(() => new AgentTurnCoordinator(null!, new Mock<IAgentActionRouter>().Object)); Assert.Throws<ArgumentNullException>(() => new AgentTurnCoordinator(new GameGenerationState(), null!)); Assert.Throws<ArgumentNullException>(() => new JsonMessageSerializer().Deserialize<object>(null!)); }
    [Fact] public void DependenciesAreRegistered() { new RegisterMessagingDependenciesCommand().Execute(); Assert.IsType<JsonMessageSerializer>(IoC.Resolve<IMessageSerializer>("Messaging.Serializer")); Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<AgentTurnCoordinator>("Messaging.Coordinator")); }
    private Mock<IWebSocketMessageContext> Context(Mock<WebSocket> socket) { var context = new Mock<IWebSocketMessageContext>(); context.SetupGet(x => x.Socket).Returns(socket.Object); context.SetupGet(x => x.MaximumMessageBytes).Returns(8192); context.SetupGet(x => x.Serializer).Returns(new JsonMessageSerializer()); context.SetupGet(x => x.Coordinator).Returns(new AgentTurnCoordinator(new GameGenerationState(), new Mock<IAgentActionRouter>().Object)); return context; }
    [Theory][InlineData(false)][InlineData(true)] public async Task DisconnectsAreReportedIncluding10053(bool wrapped) { var socket = new Mock<WebSocket>(); socket.SetupGet(x => x.State).Returns(WebSocketState.Open); Exception error = wrapped ? new WebSocketException(WebSocketError.ConnectionClosedPrematurely) : new SocketException(10053); socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>())).ThrowsAsync(error); var context = Context(socket); await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None); context.Verify(x => x.Disconnected(error), Times.Once); }
    [Fact] public async Task CloseFrameEndsLoop() { var socket = new Mock<WebSocket>(); socket.SetupGet(x => x.State).Returns(WebSocketState.Open); socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true)); var context = Context(socket); await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None); context.Verify(x => x.Disconnected(null), Times.Once); }
    [Fact] public async Task FragmentedJsonIsReassembled() { var bytes = new JsonMessageSerializer().Serialize(Message()); var socket = new Mock<WebSocket>(); socket.SetupGet(x => x.State).Returns(WebSocketState.Open); var calls = 0; socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>())).Returns((ArraySegment<byte> segment, CancellationToken _) => { calls++; if (calls == 3) return Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true)); int start = calls == 1 ? 0 : bytes.Length / 2; int length = calls == 1 ? bytes.Length / 2 : bytes.Length - start; Array.Copy(bytes, start, segment.Array!, segment.Offset, length); return Task.FromResult(new WebSocketReceiveResult(length, WebSocketMessageType.Text, calls == 2)); }); var context = Context(socket); var state = new GameGenerationState(); state.Advance("game", 1); var router = new Mock<IAgentActionRouter>(); context.SetupGet(x => x.Coordinator).Returns(new AgentTurnCoordinator(state, router.Object)); await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None); router.Verify(x => x.Route(It.IsAny<AgentActionMessage>()), Times.Once); }
    [Fact] public async Task CancellationPropagates() { var socket = new Mock<WebSocket>(); var context = Context(socket); using var cts = new CancellationTokenSource(); cts.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new WebSocketMessageHandler(context.Object).RunAsync(cts.Token)); }
    [Fact] public async Task OversizedMessagesAreRejected() { var socket = new Mock<WebSocket>(); socket.SetupGet(x => x.State).Returns(WebSocketState.Open); socket.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new WebSocketReceiveResult(4, WebSocketMessageType.Text, true)); var context = Context(socket); context.SetupGet(x => x.MaximumMessageBytes).Returns(1); await new WebSocketMessageHandler(context.Object).RunAsync(CancellationToken.None); context.Verify(x => x.Disconnected(It.IsAny<InvalidDataException>()), Times.Once); }
}
