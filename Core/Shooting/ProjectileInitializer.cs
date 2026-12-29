namespace SpaceBattle.Lib;

public interface ICompensableProjectileInitializer : IWeaponized
{
    void Withdraw();
}

public sealed class ProjectileInitializer : ICompensableProjectileInitializer
{
    private readonly ProjectileRegistry _registry;
    private readonly Guid _id;

    public ProjectileInitializer(ProjectileRegistry registry, Guid id)
    {
        ArgumentNullException.ThrowIfNull(registry);
        if (id == Guid.Empty) throw new ArgumentException("Projectile ID is required.", nameof(id));
        _registry = registry;
        _id = id;
    }

    void ICompensableProjectileInitializer.Withdraw() => _registry.Withdraw(_id);

    public void Initialize(Point position, Vector velocity, Angle direction)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(velocity);
        ArgumentNullException.ThrowIfNull(direction);
        if (position.Dimension != velocity.Dimension) throw new ArgumentException("Position and velocity dimensions must match.");
        _registry.Publish(_id, new ProjectileInitialState(position, velocity, direction));
    }
}