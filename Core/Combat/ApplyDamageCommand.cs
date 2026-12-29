namespace SpaceBattle.Lib;

public sealed class ApplyDamageCommand : ICommand
{
    private readonly IDamageApplicable _target;
    public ApplyDamageCommand(IDamageApplicable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }

    public void Execute()
    {
        var health = _target.Health;
        var damage = _target.Damage;
        ArgumentOutOfRangeException.ThrowIfNegative(health, "Health");
        ArgumentOutOfRangeException.ThrowIfNegative(damage, "Damage");
        _target.Health = damage >= health ? 0 : health - damage;
    }
}
