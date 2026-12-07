namespace SpaceBattle.Lib;
public sealed class SessionEntitiesStageFactory : ISessionEntitiesBuildable
{
    private readonly IGameSessionContext _context;
    public SessionEntitiesStageFactory(IGameSessionContext context) { ArgumentNullException.ThrowIfNull(context); _context = context; }
    public void PopulateEntities(ITransactionContext transaction)
    {
        var store = _context.Repository;
        foreach (var entity in _context.Blueprint.Entities)
        {
            var item = IoC.Resolve<IGameItem>("Game.Items.Create", entity.Properties);
            var id = entity.EntityId;
            IGameItem? previous;
            try { previous = store.Retrieve(id); }
            catch (KeyNotFoundException) { previous = null; }
            transaction.OnRollback(() =>
            {
                if (previous is null) store.Remove(id);
                else store.Save(id, previous);
            });
            store.Save(id, item);
        }
    }
}
