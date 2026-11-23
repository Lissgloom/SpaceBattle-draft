namespace SpaceBattle.Lib;

public class FireCommand : ICommand
{
    private readonly IShootable _shootable;

    public FireCommand(IShootable shootable)
    {
        ArgumentNullException.ThrowIfNull(shootable);
        _shootable = shootable;
    }

    public void Execute()
    {
        var position = _shootable.Position;
        var velocity = _shootable.Velocity;
        var direction = _shootable.Direction;
        var projectile = _shootable.Projectile;

        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(velocity);
        ArgumentNullException.ThrowIfNull(direction);
        ArgumentNullException.ThrowIfNull(projectile);
        if (position.Dimension != velocity.Dimension)
            throw new ArgumentException("Position and velocity dimensions must match.");
        projectile.Initialize(position, velocity, direction);
    }
}
