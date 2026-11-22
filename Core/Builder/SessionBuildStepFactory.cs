namespace SpaceBattle.Lib;

public sealed class SessionBuildStepFactory : ISessionScopeBuildable, ISessionStorageBuildable, ISessionEntitiesBuildable
{
    private readonly IIoc _ioc;
    private readonly IGameSessionContext _context;
    public SessionBuildStepFactory(IIoc ioc, IGameSessionContext context) { ArgumentNullException.ThrowIfNull(ioc); ArgumentNullException.ThrowIfNull(context); _ioc = ioc; _context = context; }
    public Action CreateScope => () =>
    {
        _context.Scope = _ioc.Resolve<object>("IoC.Scope.Create");
    };
    public Action InitializeStorage => () =>
    {
        _context.Repository = _ioc.Resolve<IGameRepository>("Game.Repository.Create");
        _context.CommandQueue = _ioc.Resolve<ICommandContainer>("Game.Session.CreateCommandQueue");
        Register("Game.Session.Id", _ => _context.SessionId);
        Register("Engine.Loop.FrameLimit", _ => _context.Blueprint.FrameLimit);
        Register("Game.Repository", _ => _context.Repository);
        Register("Game.Entity.Get", args => _context.Repository.Retrieve((string)args[0]));
        Register("Engine.Loop.Container", _ => _context.CommandQueue);
        var receiver = _ioc.Resolve<ICommandReceiver>("Game.Session.WrapReceiver", _context.CommandQueue);
        Register("Game.CommandsReceiver", _ => receiver);
        foreach (var spec in _context.Blueprint.MacroSpecs) { var value = spec.Value.ToArray(); Register(spec.Key, _ => value.ToArray()); }
    };
    public Action PopulateEntities => () =>
    {
        var entities = _context.Blueprint.Entities;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entity in entities) { ArgumentException.ThrowIfNullOrWhiteSpace(entity.EntityId); if (!ids.Add(entity.EntityId)) throw new InvalidOperationException("Duplicate entity ID."); }
        foreach (var entity in entities) _context.Repository.Save(entity.EntityId, _ioc.Resolve<IGameItem>("Game.Items.Create", entity.Properties));
    };
    private void Register(string key, Func<object[], object> strategy) => _ioc.Resolve<ICommand>("IoC.Register", key, strategy).Execute();
}
