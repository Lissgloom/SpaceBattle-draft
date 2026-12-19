namespace SpaceBattle.Lib;
public sealed class GameItem : IAtomicGameItem
{
    private readonly object _gate = new();
    private Dictionary<string, object> _properties;
    public GameItem() : this(new Dictionary<string, object>()) { }
    public GameItem(IDictionary<string, object> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        var snapshot = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (name, value) in properties) AddValidated(snapshot, name, value);
        _properties = snapshot;
    }
    public object GetProperty(string name) { ArgumentException.ThrowIfNullOrWhiteSpace(name); lock (_gate) return _properties[name]; }
    public void SetProperty(string name, object value) { lock (_gate) AddValidated(_properties, name, value); }

    public void Publish(IReadOnlyDictionary<string, object> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        var snapshot = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (name, value) in changes) AddValidated(snapshot, name, value);
        lock (_gate)
        {
            var next = new Dictionary<string, object>(_properties, StringComparer.Ordinal);
            foreach (var (name, value) in snapshot) next[name] = value;
            _properties = next;
        }
    }

    private static void AddValidated(Dictionary<string, object> properties, string name, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);
        properties[name] = value;
    }
}
