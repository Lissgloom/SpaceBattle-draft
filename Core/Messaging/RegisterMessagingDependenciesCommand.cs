namespace SpaceBattle.Lib;

public sealed class RegisterMessagingDependenciesCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterMessagingDependenciesCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Messaging.Serializer", (object[] args) => new JsonMessageSerializer()).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Messaging.GenerationState.Create", (object[] args) => new GameGenerationState()).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Messaging.Coordinator", (object[] args) => new AgentTurnCoordinator(Ioc.Resolve<IGenerationValidator>("Messaging.GenerationValidator"), Ioc.Resolve<IAgentActionRouter>("Messaging.Router"))).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Messaging.Handler", (object[] args) => new WebSocketMessageHandler(Ioc.Resolve<IWebSocketMessageContext>("Adapters.IWebSocketMessageContext", args))).Execute();
    }

}
