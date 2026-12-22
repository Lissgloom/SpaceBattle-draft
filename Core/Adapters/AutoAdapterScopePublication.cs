namespace SpaceBattle.Lib;

public enum AutoAdapterConflictPolicy { FailOnConflict, SkipExisting, Overwrite }

internal interface IConflictPublicationPolicy
{
    Func<object[], object> Compile(CommandRegistrationDescriptor descriptor) =>
        descriptor.CompileCommandFactoryStrategy();

    void Publish(Dictionary<string, Func<object[], object>> plan, IReadOnlyDictionary<string, string> aliases);
}

internal sealed class FailOnConflictPolicy : IConflictPublicationPolicy
{
    public void Publish(Dictionary<string, Func<object[], object>> plan, IReadOnlyDictionary<string, string> aliases) =>
        new DependencyRegistrationCommand(plan, rejectExisting: true).Execute();
}

internal sealed class OverwritePolicy : IConflictPublicationPolicy
{
    public void Publish(Dictionary<string, Func<object[], object>> plan, IReadOnlyDictionary<string, string> aliases) =>
        new DependencyRegistrationCommand(plan, rejectExisting: false).Execute();
}

internal sealed class SkipExistingPolicy : IConflictPublicationPolicy
{
    public Func<object[], object> Compile(CommandRegistrationDescriptor descriptor) =>
        descriptor.CompileCommandFactoryStrategy(descriptor.AdapterDependencyName);

    public void Publish(Dictionary<string, Func<object[], object>> plan, IReadOnlyDictionary<string, string> aliases)
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        while (true)
        {
            var pending = new Dictionary<string, Func<object[], object>>(plan, StringComparer.Ordinal);
            RemoveExisting(pending, scope);
            foreach (var (alias, qualified) in aliases)
            {
                if (pending.ContainsKey(qualified))
                    pending[qualified] = args => IoC.Resolve<object>(alias, args);
                else if (pending.ContainsKey(alias))
                    pending[alias] = args => scope.Resolve(qualified, args);
            }
            try
            {
                scope.RegisterBatch(pending, rejectExisting: true);
                return;
            }
            catch (InvalidOperationException) when (RemoveExisting(pending, scope)) { }
        }
    }

    private static bool RemoveExisting(Dictionary<string, Func<object[], object>> plan, Scope scope)
    {
        var before = plan.Count;
        foreach (var key in plan.Keys.ToArray())
            if (scope.ContainsLocalKey(key)) plan.Remove(key);
        return plan.Count != before;
    }
}