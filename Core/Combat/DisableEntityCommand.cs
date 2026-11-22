namespace SpaceBattle.Lib;

public sealed class DisableEntityCommand : ICommand
{
    private readonly IDamageable _target;
    public DisableEntityCommand(IDamageable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { if (_target.Health < 0) throw new ArgumentOutOfRangeException("Health"); if (_target.Health == 0) _target.IsActive = false; }
}
