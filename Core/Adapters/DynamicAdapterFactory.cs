using System.Collections.Frozen;
using System.Reflection;

namespace SpaceBattle.Lib;

public sealed class DynamicAdapterFactory<T> : IAdapterFactory<T> where T : class
{
    private readonly IReadOnlyDictionary<MethodInfo, Func<IReadOnlyGameItem?, object?[]?, object?>> _handlers = BuildHandlers();

    private static readonly bool RequiresWrite = typeof(T).GetInterfaces().Append(typeof(T))
        .SelectMany(role => role.GetProperties()).Any(property => property.CanWrite);

    static DynamicAdapterFactory()
    {
        AdapterGuard.RejectState(!typeof(T).IsInterface, $"Type '{typeof(T).FullName}' must be an interface.");
        AdapterGuard.RequireSupported(typeof(T));
        _ = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
    }

    internal static IReadOnlyDictionary<MethodInfo, Func<IReadOnlyGameItem?, object?[]?, object?>> BuildHandlers()
    {
        var custom = AdapterAttribute.Compile(typeof(T));
        var handlers = new Dictionary<MethodInfo, Func<IReadOnlyGameItem?, object?[]?, object?>>();
        foreach (var property in typeof(T).GetInterfaces().Append(typeof(T)).SelectMany(role => role.GetProperties()))
        {
            var key = "Properties." + property.Name;
            if (property.GetMethod is { } getter)
            {
                var read = custom.GetValueOrDefault(getter) ?? (item => IoC.Resolve<object>(key, item));
                handlers.Add(getter, (item, _) => read(RequireItem(item)));
            }
            if (property.SetMethod is { } setter)
            {
                var writeKey = key + ".Set";
                handlers.Add(setter, (item, args) =>
                {
                    AdapterGuard.RejectArgument(args is not { Length: 1 }, "Expected setter value.");
                    IoC.Resolve<ICommand>(writeKey, (IGameItem)RequireItem(item), args[0]!).Execute();
                    return null;
                });
            }
        }
        return handlers.ToFrozenDictionary();
    }

    private static IReadOnlyGameItem RequireItem(IReadOnlyGameItem? item) =>
        item ?? throw new InvalidOperationException("The adapter is not initialized.");

    public T Create(IReadOnlyGameItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        AdapterGuard.RejectArgument(RequiresWrite && item is not IGameItem,
            "A role with setters requires IGameItem.", nameof(item));

        var proxy = DispatchProxy.Create<T, IoCAdapterProxy<T>>();
        ((IoCAdapterProxy<T>)(object)proxy).Initialize(item, _handlers);
        return proxy;
    }
}
