using System.Reflection;

namespace SpaceBattle.Lib;

public sealed class DynamicAdapterFactory<T> : IAdapterFactory<T> where T : class
{
    private readonly IReadOnlyDictionary<MethodInfo, Func<IReadOnlyGameItem, object?>> _getters = AdapterAttribute.Compile(typeof(T));

    private static readonly bool RequiresWrite = typeof(T).GetInterfaces().Append(typeof(T))
        .SelectMany(role => role.GetProperties()).Any(property => property.CanWrite);

    static DynamicAdapterFactory()
    {
        if (!typeof(T).IsInterface)
        {
            throw new InvalidOperationException($"Type '{typeof(T).FullName}' must be an interface.");
        }

        if (!AdapterInterfaceContract.IsSupported(typeof(T)))
            throw new NotSupportedException($"Interface '{typeof(T).FullName}' must expose only supported properties.");

        _ = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
    }

    public T Create(IReadOnlyGameItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (RequiresWrite && item is not IGameItem)
            throw new ArgumentException("A role with setters requires IGameItem.", nameof(item));

        var proxy = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
        ((IoCAdapterProxy<T>)(object)proxy).Initialize(item, _getters);
        return proxy;
    }
}
