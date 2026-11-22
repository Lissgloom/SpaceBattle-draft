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

        projectile.Position = position;
        projectile.Velocity = velocity;
        projectile.Direction = direction;
    }
}
