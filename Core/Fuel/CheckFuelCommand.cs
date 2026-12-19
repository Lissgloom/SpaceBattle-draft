namespace SpaceBattle.Lib;
public sealed class CheckFuelCommand : ICommand
{
    private readonly IFuelCheckable _target;
    public CheckFuelCommand(IFuelCheckable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute()
    {
        var fuel = _target.Fuel;
        var consumption = _target.Consumption;
        if (fuel < 0 || consumption < 0) throw new ArgumentOutOfRangeException("Fuel");
        if (fuel < consumption) throw new InvalidOperationException("Insufficient fuel.");
    }
}
