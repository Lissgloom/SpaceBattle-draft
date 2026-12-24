namespace SpaceBattle.Lib;

public sealed class BurnFuelCommand : ICommand
{
    private readonly IFuelBurnable _target;
    public BurnFuelCommand(IFuelBurnable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute()
    {
        var fuel = _target.Fuel;
        var consumption = _target.Consumption;
        FuelGuard.CheckConsumption(fuel, consumption);
        _target.Fuel = fuel - consumption;
    }
}
