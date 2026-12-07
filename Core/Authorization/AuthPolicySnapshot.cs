using System.Collections.Immutable;

namespace SpaceBattle.Lib;

public sealed class AuthPolicySnapshot : IPermissionCheckRepository
{
    private readonly ImmutableHashSet<(string Subject, string Target, string Action)> _grants;

    internal AuthPolicySnapshot(long version, IEnumerable<(string, string, string)> grants)
    {
        PolicyVersion = version;
        _grants = grants.ToImmutableHashSet();
    }

    public long PolicyVersion { get; }

    public bool CheckPermission(string subjectId, string objectId, string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        return _grants.Contains((subjectId, objectId, action));
    }
}