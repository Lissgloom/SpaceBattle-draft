using System.Collections.Concurrent;

namespace SpaceBattle.Lib;

public sealed class GameGenerationState : IGenerationValidator
{
    private readonly ConcurrentDictionary<string, GameGeneration> _games = new(StringComparer.Ordinal);

    public void Advance(string gameId, long generation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        ArgumentOutOfRangeException.ThrowIfNegative(generation);
        var game = _games.GetOrAdd(gameId, static _ => new GameGeneration());
        lock (game)
        {
            if (generation <= game.Current) throw new InvalidOperationException("Generation must increase.");
            game.Current = generation;
        }
    }

    public bool IsCurrent(string gameId, long generation) => RunIfCurrent(gameId, generation, static () => true);

    public bool RunIfCurrent(string gameId, long generation, Func<bool> action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        ArgumentNullException.ThrowIfNull(action);
        if (generation < 0 || !_games.TryGetValue(gameId, out var game)) return false;
        lock (game) return game.Current == generation && action();
    }

    private sealed class GameGeneration
    {
        public long Current { get; set; } = -1;
    }
}
