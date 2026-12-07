using System.Collections.Immutable;

namespace SpaceBattle.Lib;
public sealed class Scope
{
    private readonly object _registrationGate = new();
    private ImmutableDictionary<string, Func<object[], object>> _dependencies =
        ImmutableDictionary.Create<string, Func<object[], object>>(StringComparer.Ordinal);
    private Scope? _parent;

    public Scope(Scope? parent = null) => _parent = parent;

    internal Scope(Scope parent, bool redirecting) : this(parent) => IsRedirecting = redirecting;

    internal bool IsRedirecting { get; }
    public Scope? Parent => Volatile.Read(ref _parent);
    internal void PublishParent(Scope parent) => Volatile.Write(ref _parent, parent);
    internal void Register(string key, Func<object[], object> strategy)
    {
        lock (_registrationGate)
            Volatile.Write(ref _dependencies, _dependencies.SetItem(key, strategy));
    }

    internal void RegisterBatch(IReadOnlyDictionary<string, Func<object[], object>> dependencies, bool rejectExisting)
    {
        lock (_registrationGate)
        {
            var next = _dependencies.ToBuilder();
            foreach (var (key, strategy) in dependencies)
            {
                if (rejectExisting && next.ContainsKey(key))
                    throw new InvalidOperationException($"Dependency '{key}' is already registered in this scope.");
                next[key] = strategy;
            }
            Volatile.Write(ref _dependencies, next.ToImmutable());
        }
    }

    internal object Resolve(string key, object[] args) => Volatile.Read(ref _dependencies).TryGetValue(key, out var strategy)
        ? strategy(args) : Parent is { } parent ? parent.Resolve(key, args) : throw new KeyNotFoundException($"Dependency '{key}' is not registered.");
}
