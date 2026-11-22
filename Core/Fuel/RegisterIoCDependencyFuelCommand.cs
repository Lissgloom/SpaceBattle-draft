namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyFuelCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyFuelCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.CheckFuel", (object[] args) => args.Length == 1 && args[0] is not null ? new CheckFuelCommand(Ioc.Resolve<IFuelable>("Adapters.IFuelable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.BurnFuel", (object[] args) => args.Length == 1 && args[0] is not null ? new BurnFuelCommand(Ioc.Resolve<IFuelable>("Adapters.IFuelable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Refuel", (object[] args) => args.Length == 1 && args[0] is not null ? new RefuelCommand(Ioc.Resolve<IRefuelable>("Adapters.IRefuelable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Specs.MoveWithFuel", (object[] args) => new string[] { "Commands.CheckFuel", "Commands.BurnFuel", "Commands.Move" }).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.MoveWithFuel", (object[] args) => new CreateMacroCommandStrategy("Specs.MoveWithFuel", Ioc).Resolve(args)).Execute();
    }

}
