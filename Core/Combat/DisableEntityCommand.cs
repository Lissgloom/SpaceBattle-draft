namespace SpaceBattle.Lib;

public sealed class DisableEntityCommand : ICommand
{
    private readonly IEntityDisableContext _target;
    public DisableEntityCommand(IEntityDisableContext target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { var health = _target.Health; if (health < 0) throw new ArgumentOutOfRangeException("Health"); if (health == 0) _target.IsActive = false; }
}
