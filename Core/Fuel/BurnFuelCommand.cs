namespace SpaceBattle.Lib;

public sealed class BurnFuelCommand : ICommand
{
    private readonly IFuelBurnable _target;
    public BurnFuelCommand(IFuelBurnable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { var fuel = _target.Fuel; var consumption = _target.Consumption; if (fuel < 0 || consumption < 0) throw new ArgumentOutOfRangeException("Fuel"); if (fuel < consumption) throw new InvalidOperationException("Insufficient fuel."); _target.Fuel = fuel - consumption; }
}
