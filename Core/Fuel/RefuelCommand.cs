namespace SpaceBattle.Lib;

public sealed class RefuelCommand : ICommand
{
    private readonly IRefuelable _target;
    public RefuelCommand(IRefuelable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { var fuel = _target.Fuel; var amount = _target.Amount; var capacity = _target.Capacity; if (fuel < 0 || capacity < fuel || amount < 0 || amount > capacity - fuel) throw new ArgumentOutOfRangeException("Amount"); _target.Fuel = fuel + amount; }
}
