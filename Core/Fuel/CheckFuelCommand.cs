namespace SpaceBattle.Lib;
public sealed class CheckFuelCommand : ICommand
{
    private readonly IFuelCheckable _target;
    public CheckFuelCommand(IFuelCheckable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() => FuelGuard.CheckConsumption(_target.Fuel, _target.Consumption);
}
