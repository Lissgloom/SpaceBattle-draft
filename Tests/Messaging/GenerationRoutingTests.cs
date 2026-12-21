using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class GenerationRoutingTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ActiveGenerationCannotAdvanceFromFactoryOrCommand(bool fromFactory)
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var receiver = new QueuedReceiver();
        var effects = 0;
        Router(state, receiver, _ =>
        {
            state.Advance("other", 2);
            if (fromFactory) state.Advance("game", 2);
            return new ActionCommand(() =>
            {
                if (!fromFactory) state.Advance("game", 2);
                effects++;
            });
        }).Route(Message());

        Assert.Throws<InvalidOperationException>(receiver.RunNext);
        Assert.True(state.IsCurrent("game", 1));
        Assert.True(state.IsCurrent("other", 2));
        state.Advance("game", 2);
        Assert.Equal(0, effects);
    }

    [Fact]
    public async Task CompletionAndAdvanceSerializeWithInFlightWork()
    {
        var state = new GameGenerationState();
        state.Complete("missing");
        Assert.Throws<ArgumentException>(() => state.Complete(" "));
        state.Advance("game", 1);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var contenders = new Barrier(3);
        var timeout = TimeSpan.FromSeconds(5);
        var work = Task.Run(() => state.RunIfCurrent("game", 1, () =>
        {
            entered.Set();
            Assert.True(release.Wait(timeout));
            state.Complete("game");
            Assert.Equal(1, state.TrackedGameCount);
            Assert.False(state.RunIfCurrent("game", 1, () => throw new Exception()));
            Assert.Throws<InvalidOperationException>(() => state.Advance("game", 2));
            return true;
        }));
        Assert.True(entered.Wait(timeout));
        var complete = Task.Run(() => { Assert.True(contenders.SignalAndWait(timeout)); state.Complete("game"); });
        var advance = Task.Run(() =>
        {
            Assert.True(contenders.SignalAndWait(timeout));
            try { state.Advance("game", 2); }
            catch (InvalidOperationException e) { Assert.Contains("completed", e.Message); }
        });
        try { Assert.True(contenders.SignalAndWait(timeout)); }
        finally { release.Set(); }
        await Task.WhenAll(work, complete, advance).WaitAsync(timeout);
        Assert.True(await work);
        Assert.False(state.IsCurrent("game", 1));
        state.Complete("game");
        Assert.Equal(0, state.TrackedGameCount);
    }

    [Fact]
    public async Task AdvanceCannotPassInFlightEnqueueAndStaleQueuedWorkDoesNotApply()
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var receiver = new QueuedReceiver();
        using var enqueueEntered = new ManualResetEventSlim();
        using var enqueueRelease = new ManualResetEventSlim();
        using var advanceStarted = new ManualResetEventSlim();
        receiver.BeforeEnqueue = () =>
        {
            enqueueEntered.Set();
            Assert.True(enqueueRelease.Wait(TimeSpan.FromSeconds(10)));
        };
        int applied = 0;
        var coordinator = new AgentTurnCoordinator(state, Router(state, receiver, _ => new ActionCommand(() => applied++)));
        var acceptance = Task.Run(() => coordinator.Accept(Message()));
        var advance = Task.Run(() =>
        {
            Assert.True(enqueueEntered.Wait(TimeSpan.FromSeconds(10)));
            advanceStarted.Set();
            state.Advance("game", 2);
        });

        try
        {
            Assert.True(advanceStarted.Wait(TimeSpan.FromSeconds(10)));
            Assert.NotSame(advance, await Task.WhenAny(advance, Task.Delay(100)));
        }
        finally
        {
            enqueueRelease.Set();
            await Task.WhenAll(acceptance, advance).WaitAsync(TimeSpan.FromSeconds(10));
        }

        Assert.True(await acceptance);
        receiver.RunNext();
        Assert.Equal(0, applied);
        Assert.False(coordinator.Accept(Message()));
        Assert.True(coordinator.Accept(Message() with { Generation = 2 }));
        receiver.RunNext();
        Assert.Equal(1, applied);
    }

    [Fact]
    public async Task InFlightCommandDoesNotBlockAnotherGameFromAdvancingAndRouting()
    {
        var state = new GameGenerationState();
        Assert.False(state.IsCurrent("game", 1));
        state.Advance("game", 1);
        Assert.False(state.IsCurrent("game", -1));
        state.Advance("other", 1);
        var first = new QueuedReceiver();
        var second = new QueuedReceiver();
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeout = TimeSpan.FromSeconds(5);
        Router(state, first, _ => new ActionCommand(() =>
        {
            entered.SetResult();
            Assert.True(release.Wait(timeout + timeout));
        })).Route(Message());
        var applied = 0;
        var router = new TrustedAgentActionRouter("other", "agent", state, second,
            new Dictionary<string, Func<AgentActionMessage, ICommand>>
            {
                ["Move"] = _ => new ActionCommand(() => applied++)
            });
        var inFlight = Task.Run(first.RunNext);
        try
        {
            await entered.Task.WaitAsync(timeout);
            await Task.Run(() =>
            {
                state.Advance("other", 2);
                var coordinator = new AgentTurnCoordinator(state, router);
                Assert.False(coordinator.Accept(Message() with { GameId = "other" }));
                Assert.True(coordinator.Accept(Message() with { GameId = "other", Generation = 2 }));
                second.RunNext();
            }).WaitAsync(timeout);
            Assert.Equal(1, applied);
        }
        finally
        {
            release.Set();
            await inFlight.WaitAsync(timeout);
        }
    }

    [Theory]
    [InlineData("other-game", "agent", "Move")]
    [InlineData("game", "other-agent", "Move")]
    [InlineData("game", "agent", "IoC.Register")]
    public void UntrustedRouteIsRejectedWithoutEnqueue(string game, string agent, string key)
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        state.Advance("other-game", 1);
        var receiver = new QueuedReceiver();
        var coordinator = new AgentTurnCoordinator(state, Router(state, receiver, _ => new EmptyCommand()));
        Assert.Throws<UnauthorizedAccessException>(() => coordinator.Accept(Message() with
        {
            GameId = game, AgentId = agent, CommandKey = key
        }));
        Assert.Equal(0, receiver.Count);
        Assert.True(coordinator.Accept(Message()));
        Assert.False(coordinator.Accept(Message()));
        Assert.Equal(1, receiver.Count);
    }

    [Fact]
    public void AllowlistAndQueuedArgumentsAreSnapshots()
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var receiver = new QueuedReceiver();
        int applied = 0;
        var actions = new Dictionary<string, Func<AgentActionMessage, ICommand>>
        {
            ["Move"] = message => new ActionCommand(() => applied = message.Arguments["distance"].GetInt32())
        };
        var router = new TrustedAgentActionRouter("game", "agent", state, receiver, actions);
        actions.Clear();
        using (var document = JsonDocument.Parse("7"))
        {
            var arguments = new Dictionary<string, JsonElement> { ["distance"] = document.RootElement };
            router.Route(Message() with { Arguments = arguments });
            arguments.Clear();
        }
        receiver.RunNext();
        Assert.Equal(7, applied);
    }

    [Fact]
    public void RejectsInvalidConfigurationAndMissingFactoryResult()
    {
        var state = new GameGenerationState();
        state.Advance("game", 1);
        var receiver = new QueuedReceiver();
        Assert.Throws<ArgumentNullException>(() => state.RunIfCurrent("game", 1, null!));
        Assert.Throws<ArgumentNullException>(() => new TrustedAgentActionRouter("game", "agent", state, receiver,
            new Dictionary<string, Func<AgentActionMessage, ICommand>> { ["Move"] = null! }));
        var router = Router(state, receiver, _ => null!);
        Assert.Throws<ArgumentNullException>(() => router.Route(null!));
        router.Route(Message());
        Assert.Throws<InvalidOperationException>(receiver.RunNext);
    }

    private static TrustedAgentActionRouter Router(GameGenerationState state, ICommandReceiver receiver,
        Func<AgentActionMessage, ICommand> factory) => new("game", "agent", state, receiver,
        new Dictionary<string, Func<AgentActionMessage, ICommand>> { ["Move"] = factory });

    private static AgentActionMessage Message() => new("game", "agent", 1, "Move", new Dictionary<string, JsonElement>());

    private sealed class QueuedReceiver : ICommandReceiver
    {
        private readonly Queue<ICommand> _queue = new();
        public Action? BeforeEnqueue { get; set; }
        public int Count => _queue.Count;
        public void Receive(ICommand command)
        {
            BeforeEnqueue?.Invoke();
            _queue.Enqueue(command);
        }
        public void RunNext() => _queue.Dequeue().Execute();
    }
}