using static SpaceBattle.Lib.RegisterIoCDependencyGameSessionBuilderCommand;

namespace SpaceBattle.Lib;
public sealed class SessionStorageStageFactory : ISessionStorageBuildable
{
    private readonly IGameSessionContext _context;
    public SessionStorageStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public Action InitializeStorage => () =>
    {
        var repository = IoC.Resolve<ISessionEntityStore>("Game.Repository.Create");
        var queue = IoC.Resolve<ICommandContainer>("Game.Session.CreateCommandQueue");
        var blueprint = _context.Blueprint;
        var receiver = IoC.Resolve<ICommandReceiver>("Game.Session.WrapReceiver", queue);
        var dependencies = new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Game.Session.Id"] = Factory(() => blueprint.SessionId),
            ["Engine.Loop.FrameLimit"] = Factory(() => blueprint.FrameLimit),
            ["GameBuilder.Repository"] = Factory(() => repository),
            ["GameBuilder.Entity.Get"] = Factory((string id) =>
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(id);
                return repository.Retrieve(id);
            }),
            ["Engine.Loop.Container"] = Factory(() => queue),
            ["Game.CommandsReceiver"] = Factory(() => receiver)
        };
        foreach (var (key, steps) in blueprint.MacroSpecs)
            dependencies.Add(key, Factory(() => steps.ToArray()));

        new DependencyRegistrationCommand(dependencies).Execute();
        _context.Repository = repository;
        _context.CommandQueue = queue;
    };
}
