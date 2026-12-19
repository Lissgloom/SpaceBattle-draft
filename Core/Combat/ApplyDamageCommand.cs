namespace SpaceBattle.Lib;

public sealed class ApplyDamageCommand : ICommand
{
    private readonly IDamageApplicable _target;
    public ApplyDamageCommand(IDamageApplicable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { var health = _target.Health; var damage = _target.Damage; if (health < 0 || damage < 0) throw new ArgumentOutOfRangeException("Damage"); _target.Health = damage >= health ? 0 : health - damage; }
}
