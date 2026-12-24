using System.Reflection;

namespace SpaceBattle.Lib;

public class IoCAdapterProxy<T> : DispatchProxy where T : class
{
    private IReadOnlyGameItem? _item;
    private IReadOnlyDictionary<MethodInfo, Func<IReadOnlyGameItem?, object?[]?, object?>>? _handlers;

    internal void Initialize(IReadOnlyGameItem item,
        IReadOnlyDictionary<MethodInfo, Func<IReadOnlyGameItem?, object?[]?, object?>> handlers)
    {
        ArgumentNullException.ThrowIfNull(item);
        _item = item;
        _handlers = handlers;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        _handlers ??= DynamicAdapterFactory<T>.BuildHandlers();
        var handler = _handlers.GetValueOrDefault(targetMethod)
            ?? throw new NotSupportedException("Only property accessors are supported.");
        return handler(_item, args);
    }
}
