namespace SpaceBattle.Lib;
public static class IoC
{
    private const string CurrentKey = "Scopes.Current";
    private const string NewKey = "Scopes.New";
    private const string SetKey = "Scopes.Current.Set";
    private const string RegisterKey = "IoC.Register";
    private static readonly ThreadLocal<Scope> Current = new(() => new Scope());
    public static T Resolve<T>(string key, string name, Func<object[], object> strategy) => Resolve<T>(key, [name, strategy]);
    public static T Resolve<T>(string key, params object[] args)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(args);
        object result = key switch
        {
            CurrentKey => Current.Value!,
            NewKey => CreateScope(args),
            SetKey => new ActionCommand(() => SetScope(args)),
            RegisterKey => Registration(args),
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
        ValidateRegistrationKey(key);
        return new ActionCommand(() => Current.Value!.Register(key, strategy));
    }

    internal static void ValidateRegistrationKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (key is CurrentKey or NewKey or SetKey or RegisterKey)
            throw new ArgumentException($"Dependency '{key}' is reserved.", nameof(key));
    }
}
