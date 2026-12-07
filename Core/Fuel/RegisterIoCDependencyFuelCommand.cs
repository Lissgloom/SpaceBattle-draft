namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyFuelCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckFuel", (object[] args) => args.Length == 1 && args[0] is not null ? new CheckFuelCommand(IoC.Resolve<IFuelCheckable>("Adapters.IFuelCheckable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.BurnFuel", (object[] args) => args.Length == 1 && args[0] is not null ? new BurnFuelCommand(IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.Refuel", (object[] args) => args.Length == 1 && args[0] is not null ? new RefuelCommand(IoC.Resolve<IRefuelable>("Adapters.IRefuelable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        new RegisterIoCDependencyTransactionalMacroCommand().Execute();
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Specs.MoveWithFuel"] = _ => new[] { "Fuel.Transaction.Check", "Fuel.Transaction.Burn", "Fuel.Transaction.Move" },
            ["Fuel.Transaction.Check"] = args =>
            {
                var command = IoC.Resolve<ICommand>("Commands.CheckFuel", args);
                return new MoveWithFuelOperation(_ => command.Execute());
            },
            ["Fuel.Transaction.Burn"] = args =>
            {
                var command = IoC.Resolve<ICommand>("Commands.BurnFuel", args);
                var fuel = IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", args);
                return new MoveWithFuelOperation(transaction =>
                {
                    var original = fuel.Fuel;
                    transaction.OnRollback(() => { if (fuel.Fuel != original) fuel.Fuel = original; });
                    command.Execute();
                });
            },
            ["Fuel.Transaction.Move"] = args =>
            {
                var command = IoC.Resolve<ICommand>("Commands.Move", args);
                var moving = IoC.Resolve<IMoving>("Adapters.IMoving", args);
                return new MoveWithFuelOperation(transaction =>
                {
                    var original = moving.Position;
                    transaction.OnRollback(() => { if (!Equals(moving.Position, original)) moving.Position = original; });
                    command.Execute();
                });
            },
            ["Macro.MoveWithFuel"] = args =>
            {
                var operations = IoC.Resolve<string[]>("Specs.MoveWithFuel")
                    .Select(key => IoC.Resolve<ITransactionalOperation>(key, args)).ToArray();
                return IoC.Resolve<ICommand>("Commands.TransactionalMacro", (object)operations);
            }
        }).Execute();
    }

}
