namespace SpaceBattle.Lib;

public sealed class CommandDrivenGameSessionBuilder : IGameSessionBuilder
{
    private readonly List<string> _steps = [];
    public IGameSessionBuilder AddStep(string stepCommandKey) { ArgumentException.ThrowIfNullOrWhiteSpace(stepCommandKey); _steps.Add(stepCommandKey); return this; }
    public GameSessionResult Build(GameSessionBlueprint blueprint)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        var priorScope = context.Scope;
        var priorRepository = context.Repository;
        var priorQueue = context.CommandQueue;
        try
        {
            IoC.Resolve<ICommand>("Game.Session.Scope.Create", context).Execute();
            GameSessionResult result = null!;
            new InSeparateScopeCommand(new ActionCommand(() =>
            {
                new TransactionalMacroCommand([new BuildOperation(transaction =>
                {
                    var build = new SessionBuildTransaction(transaction);
                    ISessionEntityBatchWriter writer = build;
                    IoC.Resolve<ICommand>("IoC.Register", "GameBuilder.BatchWriter", _ => writer).Execute();
                    try
                    {
                        var commands = _steps.Select(key => IoC.Resolve<ICommand>(key, context)).ToArray();
                        var stages = commands.Select(command => new ActionCommand(() =>
                            TransactionCoordinator.Apply(command, build))).ToArray();
                        IoC.Resolve<ICommand>("GameBuilder.Commands.Macro", (object)stages).Execute();
                        result = new GameSessionResult(context);
                        var registered = IoC.Resolve<ISessionEntityStore>("GameBuilder.Repository");
                        build.Publish(result.Repository, registered, context.Repository);
                    }
                    finally { writer = new DirectSessionEntityBatchWriter(); }
                })]).Execute();
            }), context.Scope).Execute();
            return result;
        }
        catch
        {
            context.Scope = priorScope;
            context.Repository = priorRepository;
            context.CommandQueue = priorQueue;
            throw;
        }
    }

    private sealed class BuildOperation(Action<ITransactionContext> apply) : ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction) => apply(transaction);
    }
}
