namespace SpaceBattle.Lib;
public sealed class SessionStorageStageFactory : ISessionStorageBuildable
{
    private readonly IGameSessionContext _context;
    public SessionStorageStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public Action InitializeStorage => () =>
    {
        _context.Repository = IoC.Resolve<ISessionEntityStore>("Game.Repository.Create");
        _context.CommandQueue = IoC.Resolve<ICommandContainer>("Game.Session.CreateCommandQueue");
        Register("Game.Session.Id", _ => _context.SessionId);
        Register("Engine.Loop.FrameLimit", _ => _context.Blueprint.FrameLimit);
        Register("GameBuilder.Repository", _ => _context.Repository);
        Register("GameBuilder.Entity.Get", args => _context.Repository.Retrieve((string)args[0]));
        Register("Engine.Loop.Container", _ => _context.CommandQueue);
        var receiver = IoC.Resolve<ICommandReceiver>("Game.Session.WrapReceiver", _context.CommandQueue);
        Register("Game.CommandsReceiver", _ => receiver);
        foreach (var spec in _context.Blueprint.MacroSpecs) { var value = spec.Value.ToArray(); Register(spec.Key, _ => value.ToArray()); }
    };
    private void Register(string key, Func<object[], object> strategy) => IoC.Resolve<ICommand>("IoC.Register", key, strategy).Execute();
}
