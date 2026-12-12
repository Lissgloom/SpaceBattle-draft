namespace SpaceBattle.Lib;

public sealed class DelegateSessionEntityStore : ISessionEntityStore
{
    private readonly Action<string, IGameItem> _save;
    private readonly Action<string> _remove;
    private readonly Func<string, IGameItem> _retrieve;
    private readonly Action<IReadOnlyCollection<KeyValuePair<string, IGameItem>>> _publishBatch;

    public DelegateSessionEntityStore(Action<string, IGameItem> save, Action<string> remove, Func<string, IGameItem> retrieve,
        Action<IReadOnlyCollection<KeyValuePair<string, IGameItem>>> publishBatch)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(remove);
        ArgumentNullException.ThrowIfNull(retrieve);
        ArgumentNullException.ThrowIfNull(publishBatch);
        _save = save;
        _remove = remove;
        _retrieve = retrieve;
        _publishBatch = publishBatch;
    }

    public void Save(string entityId, IGameItem entity) => _save(entityId, entity);
    public void SaveBatch(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities) => _publishBatch(SessionEntityBatch.Validate(entities));
    public void Remove(string entityId) => _remove(entityId);
    public IGameItem Retrieve(string entityId) => _retrieve(entityId);
}