namespace SpaceBattle.Lib;
public sealed class SessionScopeStageFactory : ISessionScopeBuildable
{
    private readonly IGameSessionContext _context;
    public SessionScopeStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public Action CreateScope => () =>
    {
        _context.Scope = IoC.Resolve<object>("Scopes.New");
    };
}
