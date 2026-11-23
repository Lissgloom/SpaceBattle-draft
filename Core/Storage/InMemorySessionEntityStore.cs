namespace SpaceBattle.Lib;

public class InMemorySessionEntityStore : ISessionEntityStore
{
    private readonly Dictionary<string, IGameItem> _items = new();

    public void Save(string entityId, IGameItem entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentNullException.ThrowIfNull(entity);

        _items[entityId] = entity;
    }

    public void Remove(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        _items.Remove(entityId);
    }

    public IGameItem Retrieve(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        return _items[entityId];
    }
}
