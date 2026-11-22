using System.Reflection;

namespace SpaceBattle.Lib;

public sealed class DynamicAdapterFactory<T> : IAdapterFactory<T> where T : class
{
    private readonly IIoc _ioc;
    public DynamicAdapterFactory(IIoc ioc)
    { ArgumentNullException.ThrowIfNull(ioc); _ioc = ioc; }

    static DynamicAdapterFactory()
    {
        if (!typeof(T).IsInterface)
        {
            throw new InvalidOperationException($"Type '{typeof(T).FullName}' must be an interface.");
        }
    }

    public T Create(IGameItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var proxy = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
        ((IoCAdapterProxy<T>)(object)proxy).Initialize(item, _ioc);
        return proxy;
    }
}
