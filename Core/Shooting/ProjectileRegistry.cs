namespace SpaceBattle.Lib;

public sealed record ProjectileInitialState(Point Position, Vector Velocity, Angle Direction);

public sealed class ProjectileRegistry
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, ProjectileInitialState> _states = new();

    public ProjectileInitialState Get(Guid id) => _states[id];

    internal void Withdraw(Guid id) => _states.TryRemove(id, out _);

    internal void Publish(Guid id, ProjectileInitialState state)
    {
        if (!_states.TryAdd(id, state)) throw new InvalidOperationException($"Projectile ID '{id}' is already published.");
    }
}