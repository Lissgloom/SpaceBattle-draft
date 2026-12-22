namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyAutoAdapterCommand : ICommand
{
    private readonly System.Reflection.Assembly[] _assemblies;
    public RegisterIoCDependencyAutoAdapterCommand() : this( [typeof(ICommand).Assembly]) { }
    private readonly IConflictPublicationPolicy _conflictPolicy;
    private readonly Func<Type, bool> _includeCommand;

    public RegisterIoCDependencyAutoAdapterCommand(IEnumerable<System.Reflection.Assembly> assemblies,
        AutoAdapterConflictPolicy conflictPolicy = AutoAdapterConflictPolicy.FailOnConflict,
        Func<Type, bool>? includeCommand = null)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        if (!Enum.IsDefined(conflictPolicy)) throw new ArgumentOutOfRangeException(nameof(conflictPolicy));
        IReadOnlyDictionary<AutoAdapterConflictPolicy, IConflictPublicationPolicy> policies =
            new Dictionary<AutoAdapterConflictPolicy, IConflictPublicationPolicy>
            {
                [AutoAdapterConflictPolicy.FailOnConflict] = new FailOnConflictPolicy(),
                [AutoAdapterConflictPolicy.SkipExisting] = new SkipExistingPolicy(),
                [AutoAdapterConflictPolicy.Overwrite] = new OverwritePolicy()
            };
        _conflictPolicy = policies[conflictPolicy];
        _includeCommand = includeCommand ?? (static _ => true);
        _assemblies = assemblies.Distinct().ToArray();
        foreach (var assembly in _assemblies)
            ArgumentNullException.ThrowIfNull(assembly);
    }

    public IReadOnlyList<CommandRegistrationDescriptor> DiscoverCommands() => _assemblies
        .SelectMany(assembly => assembly.GetTypes())
        .Where(type => type.IsPublic && type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters &&
            typeof(ICommand).IsAssignableFrom(type) && type.Name.EndsWith("Command", StringComparison.Ordinal))
        .Select(type => (Type: type, Constructors: type.GetConstructors()))
        .Where(candidate => candidate.Constructors is [{ } constructor] && constructor.GetParameters().Length == 1)
        .Select(candidate => (candidate.Type, Parameter: candidate.Constructors[0].GetParameters()[0].ParameterType))
        .Where(candidate => AdapterInterfaceContract.IsSupported(candidate.Parameter))
        .Where(candidate => _includeCommand(candidate.Type))
        .Select(candidate => new CommandRegistrationDescriptor(candidate.Type, candidate.Parameter))
        .ToArray();

    public void Execute() => Register(DiscoverCommands());

    public void Register(IEnumerable<CommandRegistrationDescriptor> descriptors)
    {
        ArgumentNullException.ThrowIfNull(descriptors);
        var plan = new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal);
        var interfaces = new HashSet<Type>();
        var aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var descriptor in descriptors)
        {
            ArgumentNullException.ThrowIfNull(descriptor);
            if (!AdapterInterfaceContract.IsSupported(descriptor.InterfaceType))
                throw new NotSupportedException($"Interface '{descriptor.InterfaceType.FullName}' must expose only supported properties.");
            if (interfaces.Add(descriptor.InterfaceType))
            {
                var adapter = descriptor.CompileAdapterFactoryStrategy();
                Add(descriptor.QualifiedAdapterDependencyName, adapter);
                Add(descriptor.AdapterDependencyName, adapter);
                aliases.Add(descriptor.AdapterDependencyName, descriptor.QualifiedAdapterDependencyName);
            }

            var command = _conflictPolicy.Compile(descriptor);
            Add(descriptor.QualifiedCommandDependencyName, command);
            Add(descriptor.CommandDependencyName, command);
            aliases.Add(descriptor.CommandDependencyName, descriptor.QualifiedCommandDependencyName);
        }

        _conflictPolicy.Publish(plan, aliases);

        void Add(string key, Func<object[], object> strategy)
        {
            if (!plan.TryAdd(key, strategy))
                throw new InvalidOperationException($"Auto-registration key '{key}' is ambiguous.");
        }
    }
}
