namespace SpaceBattle.Lib;

public sealed class GameSessionBlueprint
{
    public GameSessionBlueprint(string SessionId, IReadOnlyList<GameEntityBlueprint> Entities,
        IReadOnlyDictionary<string, string[]> MacroSpecs, int FrameLimit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SessionId);
        ArgumentNullException.ThrowIfNull(Entities);
        ArgumentNullException.ThrowIfNull(MacroSpecs);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(FrameLimit);
        this.SessionId = SessionId;
        this.FrameLimit = FrameLimit;

        var entities = new List<GameEntityBlueprint>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entity in Entities)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentException.ThrowIfNullOrWhiteSpace(entity.EntityId);
            ArgumentNullException.ThrowIfNull(entity.Properties);
            if (!ids.Add(entity.EntityId)) throw new InvalidOperationException("Duplicate entity ID.");
            var properties = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var (key, value) in entity.Properties)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(key);
                ArgumentNullException.ThrowIfNull(value);
                properties.Add(key, value);
            }
            entities.Add(new(entity.EntityId, new System.Collections.ObjectModel.ReadOnlyDictionary<string, object>(properties)));
        }
        this.Entities = entities.AsReadOnly();

        var specs = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var (key, steps) in MacroSpecs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            if (!key.StartsWith("Specs.", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(key[6..]))
                throw new ArgumentException("Macro specifications must use nonempty Specs.* keys.", nameof(MacroSpecs));
            ArgumentNullException.ThrowIfNull(steps);
            var copy = steps.ToArray();
            foreach (var step in copy) ArgumentException.ThrowIfNullOrWhiteSpace(step);
            specs.Add(key, Array.AsReadOnly(copy));
        }
        ValidateCycles(specs);
        this.MacroSpecs = new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<string>>(specs);
    }

    private static void ValidateCycles(IReadOnlyDictionary<string, IReadOnlyList<string>> specs)
    {
        var path = new HashSet<string>(StringComparer.Ordinal);
        var complete = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in specs.Keys) Visit(name);

        void Visit(string key)
        {
            if (complete.Contains(key) || !specs.TryGetValue(key, out var steps)) return;
            if (!path.Add(key)) throw new ArgumentException($"Recursive macro specification: {key}.");
            foreach (var step in steps)
                if (step.StartsWith("Macro.", StringComparison.Ordinal)) Visit("Specs." + step[6..]);
            path.Remove(key);
            complete.Add(key);
        }
    }

    public string SessionId { get; }
    public IReadOnlyList<GameEntityBlueprint> Entities { get; }
    public IReadOnlyDictionary<string, IReadOnlyList<string>> MacroSpecs { get; }
    public int FrameLimit { get; }
}
