namespace SpaceBattle.Lib;

public class IoCAdapterProxy<T> : System.Reflection.DispatchProxy where T : class
{
    private IReadOnlyGameItem? _item;
    private IReadOnlyDictionary<System.Reflection.MethodInfo, Func<IReadOnlyGameItem, object?>> _getters =
        System.Collections.Immutable.ImmutableDictionary<System.Reflection.MethodInfo, Func<IReadOnlyGameItem, object?>>.Empty;
    internal void Initialize(IReadOnlyGameItem item, IReadOnlyDictionary<System.Reflection.MethodInfo, Func<IReadOnlyGameItem, object?>> getters)
    {
        ArgumentNullException.ThrowIfNull(item);
        _item = item;
        _getters = getters;
    }
    protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        if (targetMethod.IsSpecialName && targetMethod.Name.StartsWith("get_", StringComparison.Ordinal))
            return _getters.TryGetValue(targetMethod, out var custom)
                ? custom(Item()) : IoC.Resolve<object>("Properties." + targetMethod.Name[4..], Item());
        if (targetMethod.IsSpecialName && targetMethod.Name.StartsWith("set_", StringComparison.Ordinal))
        {
            if (args is not { Length: 1 }) throw new ArgumentException("Expected setter value.");
            IoC.Resolve<ICommand>("Properties." + targetMethod.Name[4..] + ".Set", Item(), args[0]!).Execute();
            return null;
        }
        throw new NotSupportedException("Only property accessors are supported.");
    }

    private IReadOnlyGameItem Item() => _item ?? throw new InvalidOperationException("The adapter is not initialized.");
}
