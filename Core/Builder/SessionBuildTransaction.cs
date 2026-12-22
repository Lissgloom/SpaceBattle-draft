namespace SpaceBattle.Lib;

internal sealed class SessionBuildTransaction(ITransactionContext transaction) : ITransactionContext, ISessionEntityBatchWriter
{
    private ISessionEntityStore? _store;
    private readonly List<KeyValuePair<string, IGameItem>> _entities = [];

    public void OnRollback(Action compensation) => transaction.OnRollback(compensation);

    public void Stage(ISessionEntityStore store, IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
    {
        if (_store is not null && !ReferenceEquals(_store, store))
            throw new InvalidOperationException("One build cannot atomically publish to multiple entity stores.");
        _store = store;
        _entities.AddRange(entities);
    }

    public void Publish(ISessionEntityStore result, ISessionEntityStore registered)
    {
        if (!ReferenceEquals(result, registered) || _store is not null && !ReferenceEquals(_store, result))
            throw new InvalidOperationException("The session store changed before publication.");
        _store?.SaveBatch(_entities.AsReadOnly());
    }
}
