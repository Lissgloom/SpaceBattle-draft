namespace SpaceBattle.Lib;

public class AuthTreeRepository : IAuthRepository
{
    private readonly object _gate = new();
    private readonly IDictionary<string, IDictionary<string, HashSet<string>>> _tree;

    public AuthTreeRepository()
        : this(new Dictionary<string, IDictionary<string, HashSet<string>>>())
    {
    }

    public AuthTreeRepository(IDictionary<string, IDictionary<string, HashSet<string>>> tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        _tree = tree.ToDictionary(
            entry => entry.Key,
            entry => (IDictionary<string, HashSet<string>>)entry.Value.ToDictionary(
                item => item.Key, item => new HashSet<string>(item.Value)));
    }

    public bool CheckPermission(string subjectId, string objectId, string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        lock (_gate) return _tree.TryGetValue(subjectId, out var objects)
            && objects.TryGetValue(objectId, out var actions)
            && actions.Contains(action);
    }

    public void AddPermission(string subjectId, string objectId, string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        lock (_gate) AddValidatedPermission(subjectId, objectId, action);
    }

    private void AddValidatedPermission(string subjectId, string objectId, string action)
    {
        if (!_tree.TryGetValue(subjectId, out var objects))
        {
            objects = new Dictionary<string, HashSet<string>>();
            _tree[subjectId] = objects;
        }

        if (!objects.TryGetValue(objectId, out var actions))
        {
            actions = new HashSet<string>();
            objects[objectId] = actions;
        }

        actions.Add(action);
    }

    public void RemovePermission(string subjectId, string objectId, string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        lock (_gate) RemoveValidatedPermission(subjectId, objectId, action);
    }

    private void RemoveValidatedPermission(string subjectId, string objectId, string action)
    {
        if (!_tree.TryGetValue(subjectId, out var objects)
            || !objects.TryGetValue(objectId, out var actions)
            || !actions.Remove(action))
        {
            throw new KeyNotFoundException(
                $"Permission for subject '{subjectId}' on object '{objectId}' with action '{action}' was not found.");
        }

        if (actions.Count == 0)
        {
            objects.Remove(objectId);
        }

        if (objects.Count == 0)
        {
            _tree.Remove(subjectId);
        }
    }
}
