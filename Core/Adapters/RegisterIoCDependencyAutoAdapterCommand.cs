namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyAutoAdapterCommand : ICommand
{
    private readonly IIoc _ioc;
    private readonly System.Reflection.Assembly[] _assemblies;
    public RegisterIoCDependencyAutoAdapterCommand(IIoc ioc) : this(ioc, [typeof(ICommand).Assembly]) { }
    public RegisterIoCDependencyAutoAdapterCommand(IIoc ioc, IEnumerable<System.Reflection.Assembly> assemblies) { ArgumentNullException.ThrowIfNull(ioc); ArgumentNullException.ThrowIfNull(assemblies); _ioc = ioc; _assemblies = assemblies.ToArray(); }
    public IReadOnlyList<CommandRegistrationDescriptor> DiscoverCommands() => _assemblies.SelectMany(a => a.GetTypes()).Where(t => t.IsPublic && t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters && typeof(ICommand).IsAssignableFrom(t) && t.Name.EndsWith("Command", StringComparison.Ordinal)).Select(t => (Type: t, Ctors: t.GetConstructors())).Where(x => x.Ctors.Length == 1 && x.Ctors[0].GetParameters().Length == 1).Select(x => (x.Type, Parameter: x.Ctors[0].GetParameters()[0].ParameterType)).Where(x => x.Parameter.IsInterface && x.Parameter != typeof(IIoc) && !x.Parameter.IsGenericType && x.Parameter.GetMethods().All(m => m.IsSpecialName)).Select(x => new CommandRegistrationDescriptor(x.Type, x.Parameter)).ToArray();
    public void Execute()
    {
        foreach (var descriptor in DiscoverCommands())
        {
            _ioc.Resolve<ICommand>("IoC.Register", descriptor.AdapterDependencyName, descriptor.CompileAdapterFactoryStrategy(_ioc)).Execute();
            _ioc.Resolve<ICommand>("IoC.Register", descriptor.CommandDependencyName, descriptor.CompileCommandFactoryStrategy(_ioc)).Execute();
        }
    }
}
