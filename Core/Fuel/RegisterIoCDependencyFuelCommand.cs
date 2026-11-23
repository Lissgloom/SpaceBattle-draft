namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyFuelCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckFuel", (object[] args) => args.Length == 1 && args[0] is not null ? new CheckFuelCommand(IoC.Resolve<IFuelCheckable>("Adapters.IFuelCheckable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.BurnFuel", (object[] args) => args.Length == 1 && args[0] is not null ? new BurnFuelCommand(IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.Refuel", (object[] args) => args.Length == 1 && args[0] is not null ? new RefuelCommand(IoC.Resolve<IRefuelable>("Adapters.IRefuelable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Specs.MoveWithFuel", (object[] args) => new string[] { "Commands.CheckFuel", "Commands.BurnFuel", "Commands.Move" }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Macro.MoveWithFuel", (object[] args) => new CreateMacroCommandStrategy("Specs.MoveWithFuel").Resolve(args)).Execute();
    }

}
