namespace SpaceBattle.Lib;
public sealed class Ioc : IIoc, IDisposable
{
    private readonly ThreadLocal<Scope> _current = new(() => new Scope());
    public T Resolve<T>(string key, string name, Func<object[], object> strategy) => Resolve<T>(key, [name, strategy]);
    public T Resolve<T>(string key, params object[] args)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(args);
        object result = key switch
        {
            "IoC.Scope.Current" => _current.Value!,
            "IoC.Scope.Create" => new Scope(args.Length == 0 ? _current.Value : args[0] as Scope ?? throw new ArgumentException("Expected parent scope.")),
            "IoC.Scope.Current.Set" => new ActionCommand(() => _current.Value = args.Length == 1 && args[0] is Scope s ? s : throw new ArgumentException("Expected scope.")),
            "IoC.Register" => Registration(args),
            _ => _current.Value!.Resolve(key, args)
        };
        return (T)result;
    }
    private ICommand Registration(object[] args)
    {
        if (args.Length != 2 || args[0] is not string key || args[1] is not Func<object[], object> strategy)
            throw new ArgumentException("Expected key and dependency strategy.");
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var target = _current.Value!;
        return new ActionCommand(() => target.Register(key, strategy));
    }
    public void Dispose() => _current.Dispose();
}
