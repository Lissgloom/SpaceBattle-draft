namespace SpaceBattle.Lib;

public sealed class RegisterMessagingDependenciesCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Messaging.Serializer", (object[] args) => new JsonMessageSerializer()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Messaging.GenerationState.Create", (object[] args) => new GameGenerationState()).Execute();
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        var coordinator = new Lazy<IAgentTurnCoordinator>(() =>
        {
            IAgentTurnCoordinator? result = null;
            new InSeparateScopeCommand(new ActionCommand(() => result = new AgentTurnCoordinator(
                IoC.Resolve<IGenerationValidator>("Messaging.GenerationValidator"),
                IoC.Resolve<IAgentActionRouter>("Messaging.Router"))), scope).Execute();
            return result!;
        });
        IoC.Resolve<ICommand>("IoC.Register", "Messaging.Coordinator", _ => coordinator.Value).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Messaging.Handler", (object[] args) => new WebSocketMessageHandler(IoC.Resolve<IWebSocketMessageContext>("Adapters.IWebSocketMessageContext", args))).Execute();
    }

}
