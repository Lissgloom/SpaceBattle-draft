namespace SpaceBattle.Lib;

public sealed class RegisterStorageDependenciesCommand : ICommand
{
    public void Execute()
    {
        var repository = IoC.Resolve<IGameRepository>("Game.Repository.Factory");
        ArgumentNullException.ThrowIfNull(repository);
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Game.Repository"] = args => { CheckArity(args, 0); return repository; },
            ["Game.Entity.Get"] = args =>
            {
                var id = EntityId(args);
                return IoC.Resolve<IGameEntityReader>("Game.Repository").Retrieve(id);
            },
            ["Game.Entity.Add"] = args =>
            {
                CheckArity(args, 1);
                ArgumentNullException.ThrowIfNull(args[0]);
                return new CreateGameEntityCommand(IoC.Resolve<IGameEntityCreate>("Adapters.GameEntityCreate", args));
            },
            ["Game.Entity.Remove"] = args =>
            {
                EntityId(args);
                return new DeleteGameEntityCommand(IoC.Resolve<IGameEntityDelete>("Adapters.GameEntityDelete", args));
            }
        }).Execute();
    }

    private static string EntityId(object[] args)
    {
        CheckArity(args, 1);
        ArgumentNullException.ThrowIfNull(args[0]);
        if (args[0] is not string id) throw new ArgumentException("Expected a string entity ID.", nameof(args));
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return id;
    }

    private static void CheckArity(object[] args, int expected)
    {
        if (args.Length != expected) throw new ArgumentException($"Expected {expected} argument(s).", nameof(args));
    }
}
