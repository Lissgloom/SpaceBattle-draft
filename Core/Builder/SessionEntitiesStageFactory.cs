namespace SpaceBattle.Lib;
public sealed class SessionEntitiesStageFactory : ISessionEntitiesBuildable
{
    private readonly IGameSessionContext _context;
    public SessionEntitiesStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public Action PopulateEntities => () =>
    {
        foreach (var entity in _context.Blueprint.Entities)
            _context.Repository.Save(entity.EntityId, IoC.Resolve<IGameItem>("Game.Items.Create", entity.Properties));
    };
}
