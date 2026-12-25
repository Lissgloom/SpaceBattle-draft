namespace SpaceBattle.Lib;

public sealed class RegisterMessagingDependenciesCommand : ICommand
{
    public void Execute()
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        var coordinator = new Lazy<IAgentTurnCoordinator>(() =>
        {
            IAgentTurnCoordinator? result = null;
            new InSeparateScopeCommand(new ActionCommand(() => result = new AgentTurnCoordinator(
                IoC.Resolve<IGenerationValidator>("Messaging.GenerationValidator"),
                IoC.Resolve<IAgentActionRouter>("Messaging.Router"))), scope).Execute();
            return result!;
        });
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Messaging.Serializer"] = NoArguments(() => new JsonMessageSerializer()),
            ["Messaging.GenerationState.Create"] = NoArguments(() => new GameGenerationState()),
            ["Messaging.Coordinator"] = NoArguments(() => coordinator.Value),
            ["Messaging.Handler"] = args => args is [not null]
                ? new WebSocketMessageHandler(IoC.Resolve<IWebSocketMessageContext>("Adapters.IWebSocketMessageContext", args))
                : throw new ArgumentException("Expected one non-null adapter source.", nameof(args))
        }).Execute();
    }

    private static Func<object[], object> NoArguments(Func<object> create) => args => args.Length == 0
        ? create()
        : throw new ArgumentException("Expected no arguments.", nameof(args));
}
