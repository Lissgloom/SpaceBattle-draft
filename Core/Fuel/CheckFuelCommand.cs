namespace SpaceBattle.Lib;

public sealed class CheckFuelCommand : ICommand
{
    private readonly IFuelable _target;
    public CheckFuelCommand(IFuelable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { if (_target.Fuel < 0 || _target.Consumption < 0) throw new ArgumentOutOfRangeException("Fuel"); if (_target.Fuel < _target.Consumption) throw new InvalidOperationException("Insufficient fuel."); }
}
