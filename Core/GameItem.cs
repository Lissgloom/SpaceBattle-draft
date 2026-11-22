namespace SpaceBattle.Lib;
public sealed class GameItem : IGameItem
{
    private readonly Dictionary<string, object> _properties;
    public GameItem() : this(new Dictionary<string, object>()) { }
    public GameItem(IDictionary<string, object> properties) { ArgumentNullException.ThrowIfNull(properties); _properties = new(properties, StringComparer.Ordinal); }
    public object GetProperty(string name) { ArgumentException.ThrowIfNullOrWhiteSpace(name); return _properties[name]; }
    public void SetProperty(string name, object value) { ArgumentException.ThrowIfNullOrWhiteSpace(name); ArgumentNullException.ThrowIfNull(value); _properties[name] = value; }
}
