namespace SpaceBattle.Lib;

public class InMemoryGameRepository : IGameRepository
{
    private readonly object _gate = new();
    private bool _isPublishing;

    private void RequireWritable() =>
        StorageGuard.RejectState(_isPublishing, "The repository cannot change during publication.");
    private Dictionary<string, IGameItem> _items = new(StringComparer.Ordinal);

    public void Save(string entityId, IGameItem entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentNullException.ThrowIfNull(entity);

        lock (_gate)
        {
            RequireWritable();
            _items.Add(entityId, entity);
        }
    }

    public void SaveAndPublish(string entityId, IGameItem entity, Action publish)
    {
        ArgumentNullException.ThrowIfNull(publish);
        lock (_gate)
        {
            Save(entityId, entity);
            _isPublishing = true;
            try { publish(); }
            catch { _items.Remove(entityId); throw; }
            finally { _isPublishing = false; }
        }
    }

    public void Update(string entityId, IGameItem entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentNullException.ThrowIfNull(entity);
        lock (_gate)
        {
            RequireWritable();
            StorageGuard.RequireEntity(_items.ContainsKey(entityId), entityId);
            _items[entityId] = entity;
        }
    }

    public IReadOnlyDictionary<string, IGameItem> CaptureIndex()
    {
        lock (_gate) return new System.Collections.ObjectModel.ReadOnlyDictionary<string, IGameItem>(new Dictionary<string, IGameItem>(_items));
    }

    public void RunIndexTransaction(Action operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        lock (_gate)
        {
            RequireWritable();
            var before = new Dictionary<string, IGameItem>(_items);
            try { operation(); }
            catch { _items = before; throw; }
        }
    }

    public void Remove(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        lock (_gate)
        {
            RequireWritable();
            StorageGuard.RequireEntity(_items.Remove(entityId), entityId);
        }
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<IGameItem, ReadOnlyGameItemView> _views = new();

    IReadOnlyGameItem IGameEntityReader.Retrieve(string entityId) =>
        _views.GetValue(Retrieve(entityId), static item => new ReadOnlyGameItemView(item));

    internal static object ValueForEncoding(object value) =>
        value is ReadOnlyGameItemView view ? view.Source : value;

    private sealed class ReadOnlyGameItemView(IReadOnlyGameItem source) : IReadOnlyGameItem
    {
        public IReadOnlyGameItem Source { get; } = source;
        public object GetProperty(string name) => Source.GetProperty(name);
    }

    public IGameItem Retrieve(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        lock (_gate) return _items[entityId];
    }
}
