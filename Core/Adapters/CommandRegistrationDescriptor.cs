namespace SpaceBattle.Lib;

public sealed class CommandRegistrationDescriptor
{
    public Type CommandType { get; }
    public Type InterfaceType { get; }
    public string CommandDependencyName => "Commands." + CommandType.Name[..^"Command".Length];
    public string AdapterDependencyName => "Adapters." + InterfaceType.Name;
    public string QualifiedCommandDependencyName => "Commands." + CommandType.FullName!.Replace('.', '_');
    public string QualifiedAdapterDependencyName => "Adapters." + InterfaceType.FullName!.Replace('.', '_') + "Adapter";
    public CommandRegistrationDescriptor(Type commandType, Type interfaceType) { ArgumentNullException.ThrowIfNull(commandType); ArgumentNullException.ThrowIfNull(interfaceType); CommandType = commandType; InterfaceType = interfaceType; }
    public Func<object[], object> CompileAdapterFactoryStrategy()
    {
        var factory = Activator.CreateInstance(typeof(DynamicAdapterFactory<>).MakeGenericType(InterfaceType))!;
        var create = factory.GetType().GetMethod("Create")!;
        var args = System.Linq.Expressions.Expression.Parameter(typeof(object[]), "args");
        var item = System.Linq.Expressions.Expression.Call(typeof(CommandRegistrationDescriptor).GetMethod(nameof(RequireItem))!, args);
        var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(factory), create, item);
        return System.Linq.Expressions.Expression.Lambda<Func<object[], object>>(System.Linq.Expressions.Expression.Convert(call, typeof(object)), args).Compile();
    }
    public Func<object[], object> CompileCommandFactoryStrategy() => CompileCommandFactoryStrategy(QualifiedAdapterDependencyName);

    internal Func<object[], object> CompileCommandFactoryStrategy(string adapterKey)
    {
        var args = System.Linq.Expressions.Expression.Parameter(typeof(object[]), "args");
        var resolve = typeof(IoC).GetMethods().Single(m => m.Name == "Resolve" && m.GetParameters().Length == 2).MakeGenericMethod(InterfaceType);
        var adapter = System.Linq.Expressions.Expression.Call(resolve, System.Linq.Expressions.Expression.Constant(adapterKey), args);
        var command = System.Linq.Expressions.Expression.New(CommandType.GetConstructor([InterfaceType])!, adapter);
        var validate = System.Linq.Expressions.Expression.Call(typeof(CommandRegistrationDescriptor).GetMethod(nameof(RequireItem))!, args);
        return System.Linq.Expressions.Expression.Lambda<Func<object[], object>>(
            System.Linq.Expressions.Expression.Block(validate, System.Linq.Expressions.Expression.Convert(command, typeof(object))), args).Compile();
    }
    public static IReadOnlyGameItem RequireItem(object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Length != 1) throw new ArgumentException("Expected exactly one IReadOnlyGameItem.", nameof(args));
        ArgumentNullException.ThrowIfNull(args[0]);
        return args[0] switch
        {
            IReadOnlyGameItem item => item,
            IDictionary<string, object> { IsReadOnly: false } properties => new DictionaryItem(properties),
            IDictionary<string, object> properties => new ReadOnlyDictionaryItem(name => properties[name]),
            IReadOnlyDictionary<string, object> properties => new ReadOnlyDictionaryItem(name => properties[name]),
            _ => throw new ArgumentException("Expected IReadOnlyGameItem or IDictionary<string, object>.", nameof(args))
        };
    }

    private sealed class ReadOnlyDictionaryItem(Func<string, object> read) : IReadOnlyGameItem
    {
        public object GetProperty(string name) => read(name);
    }

    private sealed class DictionaryItem(IDictionary<string, object> properties) : IGameItem
    {
        public object GetProperty(string name) => properties[name];
        public void SetProperty(string name, object value) => properties[name] = value;
    }
}
