namespace SpaceBattle.Lib;

public enum AutoAdapterConflictPolicy { FailOnConflict, SkipExisting, Overwrite }

internal static class AutoAdapterScopePublication
{
    internal static void Publish(Dictionary<string, Func<object[], object>> plan, AutoAdapterConflictPolicy policy)
    {
        if (policy != AutoAdapterConflictPolicy.SkipExisting)
        {
            new DependencyRegistrationCommand(plan, rejectExisting: policy == AutoAdapterConflictPolicy.FailOnConflict).Execute();
            return;
        }

        var scope = IoC.Resolve<Scope>("Scopes.Current");
        while (true)
        {
            try
            {
                new DependencyRegistrationCommand(plan, rejectExisting: true).Execute();
                return;
            }
            catch (InvalidOperationException) when (RemoveExisting(plan, scope)) { }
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