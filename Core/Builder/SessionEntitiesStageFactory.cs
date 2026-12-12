namespace SpaceBattle.Lib;
public sealed class SessionEntitiesStageFactory : ISessionEntitiesBuildable
{
    private readonly IGameSessionContext _context;
    public SessionEntitiesStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public void PopulateEntities(ITransactionContext transaction)
    {
        var store = _context.Repository;
        var batch = _context.Blueprint.Entities.Select(entity => KeyValuePair.Create(entity.EntityId,
            IoC.Resolve<IGameItem>("Game.Items.Create", entity.Properties))).ToArray();
        if (transaction is SessionBuildTransaction build) build.Stage(store, batch);
        else store.SaveBatch(batch);
    }
}
