namespace SpaceBattle.Lib;

public class InMemoryGameRepository : IGameRepository
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, IGameItem> _items = new();

    public void Save(string entityId, IGameItem entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentNullException.ThrowIfNull(entity);

        _items[entityId] = entity;
    }

    public void Remove(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        _items.TryRemove(entityId, out _);
    }

    public IGameItem Retrieve(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        return _items[entityId];
    }
}
