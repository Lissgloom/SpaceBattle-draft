namespace SpaceBattle.Lib;
public sealed class SessionEntitiesStageFactory : ISessionEntitiesBuildable
{
    private readonly IGameSessionContext _context;
    public SessionEntitiesStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public Action PopulateEntities => () =>
    {
        var entities = _context.Blueprint.Entities;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entity in entities) { ArgumentException.ThrowIfNullOrWhiteSpace(entity.EntityId); if (!ids.Add(entity.EntityId)) throw new InvalidOperationException("Duplicate entity ID."); }
        foreach (var entity in entities) _context.Repository.Save(entity.EntityId, IoC.Resolve<IGameItem>("Game.Items.Create", entity.Properties));
    };
}
