namespace SpaceBattle.Lib;
public sealed class DependencyRegistrationCommand : ICommand
{
    private readonly IReadOnlyDictionary<string, Func<object[], object>> _dependencies;
    public DependencyRegistrationCommand(IReadOnlyDictionary<string, Func<object[], object>> dependencies)
    { ArgumentNullException.ThrowIfNull(dependencies); _dependencies = dependencies; }
    public void Execute() { foreach (var dependency in _dependencies) IoC.Resolve<ICommand>("IoC.Register", dependency.Key, dependency.Value).Execute(); }
}
