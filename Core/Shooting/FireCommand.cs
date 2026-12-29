namespace SpaceBattle.Lib;

public class FireCommand : ICommand, ITransactionalOperation
{
    private readonly IShootable _shootable;

    public FireCommand(IShootable shootable)
    {
        ArgumentNullException.ThrowIfNull(shootable);
        _shootable = shootable;
    }

    public void Execute() => Fire(null);

    public void Apply(ITransactionContext transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        Fire(transaction);
    }

    private void Fire(ITransactionContext? transaction)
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
        if (transaction is null)
        {
            projectile.Initialize(position, velocity, direction);
            return;
        }
        if (projectile is not ICompensableProjectileInitializer publisher)
            throw new NotSupportedException("Transactional fire requires a reversible initializer.");
        publisher.Initialize(position, velocity, direction);
        try { transaction.OnRollback(publisher.Withdraw); }
        catch (Exception original)
        {
            try { publisher.Withdraw(); }
            catch (Exception cleanup) { throw new AggregateException(original, cleanup); }
            throw;
        }
    }
}
