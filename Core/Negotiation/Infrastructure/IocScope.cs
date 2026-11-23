using System;
using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Infrastructure;

// Область регистраций IoC. Дочерний Scope видит регистрации родителя, но не меняет их.
public sealed class IocScope
{
    private readonly Dictionary<string, Func<object[], object>> _factories = new(StringComparer.Ordinal);
    private readonly IocScope? _parent;
    private readonly object _sync = new();

    public IocScope(IocScope? parent = null) => _parent = parent;

    public void Set(string key, Func<object[], object> factory)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key must not be empty", nameof(key));
        if (factory is null)
            throw new ArgumentNullException(nameof(factory));

        lock (_sync)
            _factories[key] = factory;
    }

    public bool TryGet(string key, out Func<object[], object>? factory)
    {
        for (IocScope? scope = this; scope is not null; scope = scope._parent)
        {
            lock (scope._sync)
            {
                if (scope._factories.TryGetValue(key, out factory))
                    return true;
            }
        }

        factory = null;
        return false;
    }
}


