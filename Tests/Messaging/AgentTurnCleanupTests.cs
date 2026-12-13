using System.Collections.Concurrent;
using System.Text.Json;
using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class AgentTurnCleanupTests
{
    [Fact]
    public async Task ConcurrentGamesAndAgentsKeepIndependentReservations()
    {
        using var overlap = new Barrier(2);
        var timeout = TimeSpan.FromSeconds(5);
        var routed = new ConcurrentQueue<AgentActionMessage>();
        var router = new Mock<IAgentActionRouter>();
        router.Setup(x => x.Route(It.IsAny<AgentActionMessage>())).Callback<AgentActionMessage>(message =>
        {
            if (message.AgentId == "first") Assert.True(overlap.SignalAndWait(timeout));
            routed.Enqueue(message);
        });
        var state = new GameGenerationState();
        state.Advance("a", 1);
        state.Advance("b", 1);
        var coordinator = new AgentTurnCoordinator(state, router.Object);

        await Task.WhenAll(Work("a", "first"), Work("b", "first"), Work("a", "second"), Work("b", "second"))
            .WaitAsync(timeout + timeout);
        Assert.Equal(4, routed.Count);
        Assert.Equal(2, coordinator.TrackedGameCount);

        state.Complete("a");
        Assert.True(coordinator.Remove("a"));
        Assert.False(coordinator.Remove("a"));
        Assert.False(coordinator.Accept(Message("a", "first")));
        Assert.False(coordinator.Accept(Message("b", "first")));
        Assert.Equal(1, coordinator.TrackedGameCount);
        state.Complete("b");
        Assert.True(coordinator.Remove("b"));
        Assert.Equal(0, coordinator.TrackedGameCount);

        Task Work(string game, string agent) => Task.Factory.StartNew(() =>
        {
            var message = Message(game, agent);
            Assert.True(coordinator.Accept(message));
            Assert.False(coordinator.Accept(message));
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    [Fact]
    public void FailedRouteReleasesOnlyItsReservation()
    {
        var state = new GameGenerationState();
        state.Advance("a", 1);
        var router = new Mock<IAgentActionRouter>();
        var message = Message("a", "retry");
        var failure = new InvalidOperationException("Route rejected.");
        router.SetupSequence(x => x.Route(message)).Throws(failure).Pass();
        var coordinator = new AgentTurnCoordinator(state, router.Object);
        var other = Message("a", "other");
        Assert.True(coordinator.Accept(other));
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => coordinator.Accept(message)));
        Assert.False(coordinator.Accept(other));
        Assert.True(coordinator.Accept(message));
        Assert.False(coordinator.Accept(message));
        Assert.Throws<ArgumentException>(() => coordinator.Remove(" "));
    }

    private static AgentActionMessage Message(string game, string agent) =>
        new(game, agent, 1, "Move", new Dictionary<string, JsonElement>());
}