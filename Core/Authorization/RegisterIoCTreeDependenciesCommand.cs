namespace SpaceBattle.Lib;

public class RegisterIoCTreeDependenciesCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    private readonly IDictionary<(string, string), CollisionTree> _storage;

    public RegisterIoCTreeDependenciesCommand(IDictionary<(string, string), CollisionTree> storage, IIoc ioc)
    {
        ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc;
        _storage = storage;
    }

    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Collision.Storage",
            (object[] _) => _storage).Execute();

        RegisterAdaptedCommand<ICollisionTreeCreatable>(
            "CollisionTree.Create",
            "Adapters.ICollisionTreeCreatable",
            ctx => new CreateCollisionTreeCommand(ctx));

        RegisterAdaptedCommand<ICollisionFileReadable>(
            "CollisionTree.ReadFile",
            "Adapters.ICollisionFileReadable",
            ctx => new ReadCollisionInfoFileCommand(ctx));

        RegisterAdaptedCommand<ICollisionInfoCreatable>(
            "CollisionInfo.Create",
            "Adapters.ICollisionInfoCreatable",
            ctx => new CreateCollisionInfoCommand(ctx));

        RegisterAdaptedCommand<ICollisionFileWritable>(
            "CollisionInfo.WriteFile",
            "Adapters.ICollisionFileWritable",
            ctx => new WriteCollisionInfoFileCommand(ctx));

        RegisterAdaptedCommand<ICollisionStorageEntry>(
            "Collision.Tree.Add",
            "Adapters.ICollisionStorageEntry",
            ctx => new AddToStorageCommand(ctx));

        RegisterAdaptedCommand<ICollisionCheckable>(
            "Commands.CheckCollisions",
            "Adapters.ICollisionCheckable",
            ctx => new CheckCollisionsCommand(ctx));

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Specs.MoveWithCollisionCheck",
            (object[] _) => new[] { "Commands.Move", "Commands.CheckCollisions" }).Execute();

        var macroStrategy = new CreateMacroCommandStrategy("Specs.MoveWithCollisionCheck", Ioc);
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Macro.MoveWithCollisionCheck",
            (object[] args) => macroStrategy.Resolve(args)).Execute();
    }

    private void RegisterAdaptedCommand<TAdapter>(
        string commandKey,
        string adapterKey,
        Func<TAdapter, SpaceBattle.Lib.ICommand> factory)
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            commandKey,
            (object[] args) =>
            {
                if (args.Length < 1 || args[0] is null)
                {
                    throw new ArgumentException($"Expected non-null arguments for '{commandKey}'.");
                }

                var adapter = Ioc.Resolve<TAdapter>(adapterKey, args);
                return factory(adapter);
            }).Execute();
    }
}
