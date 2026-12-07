namespace SpaceBattle.Lib;

public sealed class GameGenerationState : IGenerationValidator
{
    private readonly object _gate = new();
    private readonly Dictionary<string, long> _generations = new(StringComparer.Ordinal);
    public void Advance(string gameId, long generation) { ArgumentException.ThrowIfNullOrWhiteSpace(gameId); if (generation < 0) throw new ArgumentOutOfRangeException(nameof(generation)); lock (_gate) { if (_generations.TryGetValue(gameId, out var previous) && generation <= previous) throw new InvalidOperationException("Generation must increase."); _generations[gameId] = generation; } }
    public bool IsCurrent(string gameId, long generation) => RunIfCurrent(gameId, generation, static () => true);

    public bool RunIfCurrent(string gameId, long generation, Func<bool> action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        ArgumentNullException.ThrowIfNull(action);
        lock (_gate)
            return _generations.TryGetValue(gameId, out var current) && current == generation && action();
    }
}
