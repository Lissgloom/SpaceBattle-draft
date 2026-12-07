using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace SpaceBattle.Lib;

public enum AutoAdapterConflictPolicy { FailOnConflict, SkipExisting, Overwrite }

internal static class AutoAdapterScopePublication
{
    internal static void Publish(Scope scope, Dictionary<string, Func<object[], object>> plan, AutoAdapterConflictPolicy policy)
    {
        if (policy != AutoAdapterConflictPolicy.SkipExisting)
        {
            scope.RegisterBatch(plan, rejectExisting: policy == AutoAdapterConflictPolicy.FailOnConflict);
            return;
        }

        lock (RegistrationGate(scope))
        {
            var existing = Dependencies(scope);
            foreach (var key in plan.Keys.ToArray())
                if (existing.ContainsKey(key)) plan.Remove(key);
            scope.RegisterBatch(plan, rejectExisting: true);
        }
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_registrationGate")]
    private static extern ref object RegistrationGate(Scope scope);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_dependencies")]
    private static extern ref ImmutableDictionary<string, Func<object[], object>> Dependencies(Scope scope);
}