namespace SpaceBattle.Lib;

public sealed class CommandRegistrationDescriptor
{
    public Type CommandType { get; }
    public Type InterfaceType { get; }
    public string CommandDependencyName => "Commands." + CommandType.FullName;
    public string AdapterDependencyName => "Adapter." + InterfaceType.FullName + "Adapter";
    public CommandRegistrationDescriptor(Type commandType, Type interfaceType) { ArgumentNullException.ThrowIfNull(commandType); ArgumentNullException.ThrowIfNull(interfaceType); CommandType = commandType; InterfaceType = interfaceType; }
    public Func<object[], object> CompileAdapterFactoryStrategy(IIoc ioc)
    {
        ArgumentNullException.ThrowIfNull(ioc);
        var factory = Activator.CreateInstance(typeof(DynamicAdapterFactory<>).MakeGenericType(InterfaceType), ioc)!;
        var create = factory.GetType().GetMethod("Create")!;
        var args = System.Linq.Expressions.Expression.Parameter(typeof(object[]), "args");
        var item = System.Linq.Expressions.Expression.Call(typeof(CommandRegistrationDescriptor).GetMethod(nameof(RequireItem))!, args);
        var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(factory), create, item);
        return System.Linq.Expressions.Expression.Lambda<Func<object[], object>>(System.Linq.Expressions.Expression.Convert(call, typeof(object)), args).Compile();
    }
    public Func<object[], object> CompileCommandFactoryStrategy(IIoc ioc)
    {
        ArgumentNullException.ThrowIfNull(ioc);
        var args = System.Linq.Expressions.Expression.Parameter(typeof(object[]), "args");
        var resolve = typeof(IIoc).GetMethods().Single(m => m.Name == "Resolve" && m.GetParameters().Length == 2).MakeGenericMethod(InterfaceType);
        var adapter = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(ioc), resolve, System.Linq.Expressions.Expression.Constant(AdapterDependencyName), args);
        var command = System.Linq.Expressions.Expression.New(CommandType.GetConstructor([InterfaceType])!, adapter);
        return System.Linq.Expressions.Expression.Lambda<Func<object[], object>>(System.Linq.Expressions.Expression.Convert(command, typeof(object)), args).Compile();
    }
    public static IGameItem RequireItem(object[] args) => args.Length == 1 && args[0] is IGameItem item ? item : throw new ArgumentException("Expected IGameItem.");
}
