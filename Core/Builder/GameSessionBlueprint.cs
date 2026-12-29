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
            BuilderGuard.RejectState(!ids.Add(entity.EntityId), "Duplicate entity ID.");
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
            BuilderGuard.RejectArgument(!key.StartsWith("Specs.", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(key[6..]),
                "Macro specifications must use nonempty Specs.* keys.", nameof(MacroSpecs));
            ArgumentNullException.ThrowIfNull(steps);
            var copy = steps.ToArray();
            foreach (var step in copy) ArgumentException.ThrowIfNullOrWhiteSpace(step);
            specs.Add(key, Array.AsReadOnly(copy));
        }
        ValidateMacros(specs);
        this.MacroSpecs = new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<string>>(specs);
    }

    private static void ValidateMacros(IReadOnlyDictionary<string, IReadOnlyList<string>> specs)
    {
        const int maxDepth = 64;
        var path = new HashSet<string>(StringComparer.Ordinal);
        var heights = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in specs.Keys) Visit(name);

        int Visit(string key)
        {
            if (!specs.TryGetValue(key, out var steps)) return 0;
            if (heights.TryGetValue(key, out var height)) return height;
            BuilderGuard.RejectArgument(path.Count >= maxDepth, $"Macro depth exceeds {maxDepth}.");
            BuilderGuard.RejectArgument(!path.Add(key), $"Recursive macro specification: {key}.");
            height = 1;
            foreach (var step in steps)
                if (step.StartsWith("Macro.", StringComparison.Ordinal))
                    height = Math.Max(height, 1 + Visit("Specs." + step[6..]));
            path.Remove(key);
            BuilderGuard.RejectArgument(height > maxDepth, $"Macro depth exceeds {maxDepth}.");
            heights.Add(key, height);
            return height;
        }
    }

    public string SessionId { get; }
    public IReadOnlyList<GameEntityBlueprint> Entities { get; }
    public IReadOnlyDictionary<string, IReadOnlyList<string>> MacroSpecs { get; }
    public int FrameLimit { get; }
}
