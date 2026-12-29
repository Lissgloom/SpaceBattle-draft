using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class MessagingConcurrencyTests : IocFixture
{
    [Fact] public void ConcurrentDuplicateMessagesRouteOnce()
    {
        var state = new GameGenerationState(); state.Advance("game", 1);
        int routed = 0;
        var router = new Mock<IAgentActionRouter>();
        router.Setup(x => x.Route(It.IsAny<AgentActionMessage>())).Callback(() => Interlocked.Increment(ref routed));
        var coordinator = new AgentTurnCoordinator(state, router.Object);
        var message = new AgentActionMessage("game", "agent", 1, "Move", new Dictionary<string, System.Text.Json.JsonElement>());
        Parallel.For(0, 1000, _ => coordinator.Accept(message));
        Assert.Equal(1, routed);
    }

    [Fact] public void CoordinatorLifetimeIsStableWithinRegistrationScope()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Messaging.GenerationValidator", _ => new GameGenerationState()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Messaging.Router", _ => new Mock<IAgentActionRouter>().Object).Execute();
        IAgentTurnCoordinator? first = null;
        var root = IoC.Resolve<Scope>("Scopes.Current");
        foreach (var scope in new[] { new Scope(root), new Scope(root) })
            new InSeparateScopeCommand(new ActionCommand(() => {
                new RegisterMessagingDependenciesCommand().Execute();
                var coordinator = IoC.Resolve<IAgentTurnCoordinator>("Messaging.Coordinator");
                Assert.Same(coordinator, IoC.Resolve<IAgentTurnCoordinator>("Messaging.Coordinator"));
                if (first is null) first = coordinator; else Assert.NotSame(first, coordinator);
            }), scope).Execute();
    }
}