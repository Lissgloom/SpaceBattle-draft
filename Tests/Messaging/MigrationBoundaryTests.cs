using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class MigrationBoundaryTests
{
    [Fact]
    public void MigrationMayTargetAnotherBufferWhileItQueuesMessages()
    {
        var target = Mock.Of<IAgentTurnCoordinator>();
        var first = new AgentMigrationBuffer(target, 1);
        var second = new AgentMigrationBuffer(target, 1);
        first.BeginMigration();
        second.BeginMigration();
        Assert.Equal(0, first.CompleteMigration(second));
        Assert.Throws<ArgumentException>(() => second.CompleteMigration(first));
        Assert.Equal(0, second.CompleteMigration(target));
    }

    [Fact]
    public void BoundaryRejectsForwardingLoopBeforeReplay()
    {
        var target = Mock.Of<IAgentTurnCoordinator>();
        var source = new AgentMigrationBuffer(target, 1);
        var middle = new AgentMigrationBuffer(source, 1);
        source.BeginMigration();
        Assert.Throws<ArgumentException>(() => source.CompleteMigration(middle));
        Assert.Equal(0, source.CompleteMigration(new AgentMigrationBuffer(target, 1)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BoundaryPreservesTransportFailureWhenCleanupFails(bool abort)
    {
        var socket = new Mock<System.Net.WebSockets.WebSocket>();
        var context = new Mock<IWebSocketMessageContext>();
        context.SetupGet(c => c.Socket).Returns(socket.Object);
        context.SetupGet(c => c.MaximumMessageBytes).Returns(32);
        Exception original = abort ? new InvalidDataException("bad payload") : new IOException("read");
        var cleanup = new InvalidOperationException("cleanup");
        socket.SetupGet(s => s.State).Throws(original);
        if (abort) socket.Setup(s => s.Abort()).Throws(cleanup);
        else context.Setup(c => c.Disconnected(original)).Throws(cleanup);
        var handler = new WebSocketMessageHandler(context.Object);
        var failure = await Assert.ThrowsAsync<AggregateException>(() => handler.RunAsync(CancellationToken.None));
        Assert.Equal([original, cleanup], failure.InnerExceptions);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MigrationRejectsSelfAndAllowsRetry(bool tryComplete)
    {
        var target = Mock.Of<IAgentTurnCoordinator>();
        var buffer = new AgentMigrationBuffer(target, 1);
        buffer.BeginMigration();
        if (tryComplete) Assert.Throws<ArgumentException>(() => buffer.CompleteMigration(buffer, out _));
        else Assert.Throws<ArgumentException>(() => buffer.CompleteMigration(buffer));
        Assert.Equal(0, buffer.CompleteMigration(target));
    }
}
