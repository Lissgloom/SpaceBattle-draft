namespace SpaceBattle.Lib;
public sealed class DependencyRegistrationCommand : ICommand
{
    private readonly IReadOnlyDictionary<string, Func<object[], object>> _dependencies;
    private readonly bool _rejectExisting;

    public DependencyRegistrationCommand(
        IReadOnlyDictionary<string, Func<object[], object>> dependencies,
        bool rejectExisting = false)
    {
        ArgumentNullException.ThrowIfNull(dependencies);
        var snapshot = new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal);
        foreach (var (key, strategy) in dependencies)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(strategy);
            snapshot.Add(key, strategy);
        }
        _dependencies = snapshot;
        _rejectExisting = rejectExisting;
    }

    public void Execute() => IoC.Resolve<Scope>("Scopes.Current").RegisterBatch(_dependencies, _rejectExisting);
}
