namespace SpaceBattle.Lib;
public sealed class GameItem : IGameItem
{
    private readonly object _gate = new();
    private Dictionary<string, object> _properties;
    public GameItem() : this(new Dictionary<string, object>()) { }
    public GameItem(IDictionary<string, object> properties) { ArgumentNullException.ThrowIfNull(properties); _properties = new(properties, StringComparer.Ordinal); }
    public object GetProperty(string name) { ArgumentException.ThrowIfNullOrWhiteSpace(name); lock (_gate) return _properties[name]; }
    public void SetProperty(string name, object value) { ArgumentException.ThrowIfNullOrWhiteSpace(name); ArgumentNullException.ThrowIfNull(value); lock (_gate) _properties[name] = value; }

    internal void Publish(IReadOnlyDictionary<string, object> changes)
    {
        lock (_gate)
        {
            var next = new Dictionary<string, object>(_properties, StringComparer.Ordinal);
            foreach (var (name, value) in changes) next[name] = value;
            _properties = next;
        }
    }
}
