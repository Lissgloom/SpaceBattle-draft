namespace SpaceBattle.Lib;

public enum AutoAdapterConflictPolicy { FailOnConflict, SkipExisting, Overwrite }

internal static class AutoAdapterScopePublication
{
    internal static void Publish(Dictionary<string, Func<object[], object>> plan, IReadOnlyDictionary<string, string> aliases, AutoAdapterConflictPolicy policy)
    {
        if (policy != AutoAdapterConflictPolicy.SkipExisting)
        {
            new DependencyRegistrationCommand(plan, rejectExisting: policy == AutoAdapterConflictPolicy.FailOnConflict).Execute();
            return;
        }

        var scope = IoC.Resolve<Scope>("Scopes.Current");
        while (true)
        {
            var pending = new Dictionary<string, Func<object[], object>>(plan, StringComparer.Ordinal);
            RemoveExisting(pending, scope);
            foreach (var (alias, qualified) in aliases)
            {
                if (scope.ContainsLocalKey(qualified))
                {
                    if (pending.ContainsKey(alias)) pending[alias] = args => scope.Resolve(qualified, args);
                }
                else if (pending.ContainsKey(qualified))
                    pending[qualified] = args => scope.Resolve(alias, args);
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