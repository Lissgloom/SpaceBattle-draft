namespace SpaceBattle.Lib;

public class IoCAdapterProxy<T> : System.Reflection.DispatchProxy where T : class
{
    private IGameItem? _item;
    internal void Initialize(IGameItem item) { ArgumentNullException.ThrowIfNull(item); _item = item; }
    protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        if (targetMethod.IsSpecialName && targetMethod.Name.StartsWith("get_", StringComparison.Ordinal))
            return IoC.Resolve<object>("Properties." + targetMethod.Name[4..], Item());
        if (targetMethod.IsSpecialName && targetMethod.Name.StartsWith("set_", StringComparison.Ordinal))
        {
            if (args is not { Length: 1 }) throw new ArgumentException("Expected setter value.");
            IoC.Resolve<ICommand>("Properties." + targetMethod.Name[4..] + ".Set", Item(), args[0]!).Execute();
            return null;
        }
        throw new NotSupportedException("Only property accessors are supported.");
    }

    private IGameItem Item() => _item ?? throw new InvalidOperationException("The adapter is not initialized.");
}
