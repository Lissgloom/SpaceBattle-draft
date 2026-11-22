namespace SpaceBattle.Lib;
public sealed class DependencyRegistrationCommand : ICommand
{
    private readonly IIoc _ioc;
    private readonly IReadOnlyDictionary<string, Func<object[], object>> _dependencies;
    public DependencyRegistrationCommand(IIoc ioc, IReadOnlyDictionary<string, Func<object[], object>> dependencies)
    { ArgumentNullException.ThrowIfNull(ioc); ArgumentNullException.ThrowIfNull(dependencies); _ioc = ioc; _dependencies = dependencies; }
    public void Execute() { foreach (var dependency in _dependencies) _ioc.Resolve<ICommand>("IoC.Register", dependency.Key, dependency.Value).Execute(); }
}
