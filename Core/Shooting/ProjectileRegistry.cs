namespace SpaceBattle.Lib;

public sealed record ProjectileInitialState(Point Position, Vector Velocity, Angle Direction);

// One registry per game. Readers never observe a partly initialized projectile.
public sealed class ProjectileRegistry
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, ProjectileInitialState> _states = new();

    public ProjectileInitialState Get(Guid id) => _states[id];

    internal void Publish(Guid id, ProjectileInitialState state)
    {
        if (!_states.TryAdd(id, state)) throw new InvalidOperationException("Projectile ID is already published.");
    }
}