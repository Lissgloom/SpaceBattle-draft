namespace SpaceBattle.Lib;

internal sealed class SessionBuildTransaction(ITransactionContext transaction) : ITransactionContext, ISessionEntityBatchWriter
{
    private ISessionEntityStore? _store;
    private readonly List<KeyValuePair<string, IGameItem>> _entities = [];

    public void OnRollback(Action compensation) => transaction.OnRollback(compensation);

    public void Stage(ITransactionContext context, ISessionEntityStore store,
        IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
    {
        BuilderGuard.RejectState(_store is not null && !ReferenceEquals(_store, store),
            "One build cannot atomically publish to multiple entity stores.");
        _store = store;
        _entities.AddRange(entities);
    }

    public void Publish(ISessionEntityStore result, ISessionEntityStore registered)
    {
        BuilderGuard.RejectState(!ReferenceEquals(result, registered) || _store is not null && !ReferenceEquals(_store, result),
            "The session store changed before publication.");
        Publish();
    }

    public void Publish() => _store?.SaveBatch(_entities.AsReadOnly());
}
