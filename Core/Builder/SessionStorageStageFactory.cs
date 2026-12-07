namespace SpaceBattle.Lib;
public sealed class SessionStorageStageFactory : ISessionStorageBuildable
{
    private readonly IGameSessionContext _context;
    public SessionStorageStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public Action InitializeStorage => () =>
    {
        _context.Repository = IoC.Resolve<ISessionEntityStore>("Game.Repository.Create");
        _context.CommandQueue = IoC.Resolve<ICommandContainer>("Game.Session.CreateCommandQueue");
        var repository = _context.Repository;
        var queue = _context.CommandQueue;
        var blueprint = _context.Blueprint;
        Register("Game.Session.Id", _ => blueprint.SessionId);
        Register("Engine.Loop.FrameLimit", _ => blueprint.FrameLimit);
        Register("GameBuilder.Repository", _ => repository);
        Register("GameBuilder.Entity.Get", args => repository.Retrieve((string)args[0]));
        Register("Engine.Loop.Container", _ => queue);
        var receiver = IoC.Resolve<ICommandReceiver>("Game.Session.WrapReceiver", queue);
        Register("Game.CommandsReceiver", _ => receiver);
        foreach (var spec in _context.Blueprint.MacroSpecs) { var value = spec.Value.ToArray(); Register(spec.Key, _ => value.ToArray()); }
    };
    private void Register(string key, Func<object[], object> strategy) => IoC.Resolve<ICommand>("IoC.Register", key, strategy).Execute();
}
