namespace SpaceBattle.Lib;

public sealed class RefuelCommand : ICommand
{
    private readonly IRefuelable _target;
    public RefuelCommand(IRefuelable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute()
    {
        var fuel = _target.Fuel;
        var amount = _target.Amount;
        FuelGuard.CheckRefill(fuel, amount, _target.Capacity);
        _target.Fuel = fuel + amount;
    }
}
