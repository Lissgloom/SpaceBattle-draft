using System.Collections.Concurrent;

namespace SpaceBattle.Lib;

public sealed class GameGenerationState : IGenerationValidator
{
    private readonly ConcurrentDictionary<string, GameGeneration> _games = new(StringComparer.Ordinal);

    public int TrackedGameCount => _games.Count;

    public void Advance(string gameId, long generation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        ArgumentOutOfRangeException.ThrowIfNegative(generation);
        var game = _games.GetOrAdd(gameId, static _ => new GameGeneration());
        lock (game)
        {
            MessagingGuard.EnsureState(!game.Completed, "The game has completed.");
            MessagingGuard.EnsureState(game.Active == 0, "Cannot advance during an active turn.");
            MessagingGuard.EnsureState(generation > game.Current, "Generation must increase.");
            game.Current = generation;
        }
    }

    public bool IsCurrent(string gameId, long generation) => RunIfCurrent(gameId, generation, static () => true);

    public bool RunIfCurrent(string gameId, long generation, Func<bool> action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        ArgumentNullException.ThrowIfNull(action);
        if (generation < 0 || !_games.TryGetValue(gameId, out var game)) return false;
        lock (game)
        {
            if (game.Completed || game.Current != generation) return false;
            game.Active++;
            try { return action(); }
            finally
            {
                game.Active--;
                RemoveIfIdle(gameId, game);
            }
        }
    }

    public void Complete(string gameId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        if (!_games.TryGetValue(gameId, out var game)) return;
        lock (game)
        {
            game.Completed = true;
            RemoveIfIdle(gameId, game);
        }
    }

    private void RemoveIfIdle(string gameId, GameGeneration game)
    {
        if (game.Completed && game.Active == 0) _games.TryRemove(new KeyValuePair<string, GameGeneration>(gameId, game));
    }

    private sealed class GameGeneration
    {
        public long Current { get; set; } = -1;
        public int Active { get; set; }
        public bool Completed { get; set; }
    }
}
