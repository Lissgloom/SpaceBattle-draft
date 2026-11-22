namespace SpaceBattle.Lib;
public sealed class Scope(Scope? parent = null)
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Func<object[], object>> _dependencies = new(StringComparer.Ordinal);
    public Scope? Parent { get; } = parent;
    internal void Register(string key, Func<object[], object> strategy) => _dependencies[key] = strategy;
    internal object Resolve(string key, object[] args) => _dependencies.TryGetValue(key, out var strategy)
        ? strategy(args) : Parent is not null ? Parent.Resolve(key, args) : throw new KeyNotFoundException($"Dependency '{key}' is not registered.");
}
