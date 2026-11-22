namespace SpaceBattle.Lib;

public class IoCAdapterProxy<T> : System.Reflection.DispatchProxy where T : class
{
    private IGameItem _item = null!;
    private IIoc _ioc = null!;
    internal void Initialize(IGameItem item, IIoc ioc) { ArgumentNullException.ThrowIfNull(item); ArgumentNullException.ThrowIfNull(ioc); _item = item; _ioc = ioc; }
    protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        if (targetMethod.IsSpecialName && targetMethod.Name.StartsWith("get_", StringComparison.Ordinal)) return _ioc.Resolve<object>("Properties." + targetMethod.Name[4..], _item);
        if (targetMethod.IsSpecialName && targetMethod.Name.StartsWith("set_", StringComparison.Ordinal)) { if (args is not { Length: 1 }) throw new ArgumentException("Expected setter value."); _ioc.Resolve<ICommand>("Properties." + targetMethod.Name[4..] + ".Set", _item, args[0]!).Execute(); return null; }
        throw new NotSupportedException("Only property accessors are supported.");
    }
}
