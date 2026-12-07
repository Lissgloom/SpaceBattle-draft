namespace SpaceBattle.Lib;

public sealed class DelegateSessionEntityStore : ISessionEntityStore
{
    private readonly Action<string, IGameItem> _save;
    private readonly Action<string> _remove;
    private readonly Func<string, IGameItem> _retrieve;

    public DelegateSessionEntityStore(Action<string, IGameItem> save, Action<string> remove, Func<string, IGameItem> retrieve)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(remove);
        ArgumentNullException.ThrowIfNull(retrieve);
        _save = save;
        _remove = remove;
        _retrieve = retrieve;
    }

    public void Save(string entityId, IGameItem entity) => _save(entityId, entity);
    public void Remove(string entityId) => _remove(entityId);
    public IGameItem Retrieve(string entityId) => _retrieve(entityId);
}