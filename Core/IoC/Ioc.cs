namespace SpaceBattle.Lib;
public static class IoC
{
    private static readonly ThreadLocal<Scope> Current = new(() => new Scope());
    public static T Resolve<T>(string key, string name, Func<object[], object> strategy) => Resolve<T>(key, [name, strategy]);
    public static T Resolve<T>(string key, params object[] args)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(args);
        object result = key switch
        {
            "Scopes.Current" => Current.Value!,
            "Scopes.New" => CreateScope(args),
            "Scopes.Current.Set" => new ActionCommand(() => SetScope(args)),
            "IoC.Register" => Registration(args),
            _ => Current.Value!.Resolve(key, args)
        };
        return (T)result;
    }
    private static Scope CreateScope(object[] args)
    {
        if (args.Length == 0) return new Scope(Current.Value);
        if (args.Length != 1 || args[0] is not Scope parent)
            throw new ArgumentException("Expected exactly one parent scope.");
        return new Scope(parent);
    }
    private static void SetScope(object[] args)
    {
        if (args.Length != 1 || args[0] is not Scope scope)
            throw new ArgumentException("Expected exactly one scope.");
        Current.Value = scope;
    }
    private static ICommand Registration(object[] args)
    {
        if (args.Length != 2 || args[0] is not string key || args[1] is not Func<object[], object> strategy)
            throw new ArgumentException("Expected key and dependency strategy.");
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var target = Current.Value!;
        return new ActionCommand(() => target.Register(key, strategy));
    }
}
