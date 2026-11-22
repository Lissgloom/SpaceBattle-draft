namespace SpaceBattle.Lib;

public sealed class GameGenerationState : IGenerationValidator
{
    private readonly Dictionary<string, long> _generations = new(StringComparer.Ordinal);
    public void Advance(string gameId, long generation) { ArgumentException.ThrowIfNullOrWhiteSpace(gameId); if (generation < 0) throw new ArgumentOutOfRangeException(nameof(generation)); if (_generations.TryGetValue(gameId, out var previous) && generation <= previous) throw new InvalidOperationException("Generation must increase."); _generations[gameId] = generation; }
    public bool IsCurrent(string gameId, long generation) { ArgumentException.ThrowIfNullOrWhiteSpace(gameId); return _generations.TryGetValue(gameId, out var current) && current == generation; }
}
