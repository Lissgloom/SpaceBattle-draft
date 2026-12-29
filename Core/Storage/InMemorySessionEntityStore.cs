namespace SpaceBattle.Lib;

public class InMemorySessionEntityStore : ISessionEntityStore
{
    private readonly object _gate = new();
    private Dictionary<string, IGameItem> _items = new(StringComparer.Ordinal);

    public void Save(string entityId, IGameItem entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentNullException.ThrowIfNull(entity);

        lock (_gate) _items[entityId] = entity;
    }

    public void SaveBatch(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
    {
        var batch = SessionEntityBatch.Validate(entities);
        lock (_gate)
        {
            var next = new Dictionary<string, IGameItem>(_items, StringComparer.Ordinal);
            foreach (var (id, item) in batch) next[id] = item;
            _items = next;
        }
    }

    public void Remove(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        lock (_gate) _items.Remove(entityId);
    }

    public IGameItem Retrieve(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        lock (_gate) return _items[entityId];
    }
}
