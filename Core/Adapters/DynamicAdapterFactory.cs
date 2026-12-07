using System.Reflection;

namespace SpaceBattle.Lib;

public sealed class DynamicAdapterFactory<T> : IAdapterFactory<T> where T : class
{

    static DynamicAdapterFactory()
    {
        if (!typeof(T).IsInterface)
        {
            throw new InvalidOperationException($"Type '{typeof(T).FullName}' must be an interface.");
        }

        if (!AdapterInterfaceContract.IsSupported(typeof(T)))
            throw new NotSupportedException($"Interface '{typeof(T).FullName}' must expose only supported properties.");

        // Generate the proxy type while the registration plan is still private.
        _ = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
    }

    public T Create(IGameItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var proxy = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
        ((IoCAdapterProxy<T>)(object)proxy).Initialize(item);
        return proxy;
    }
}
