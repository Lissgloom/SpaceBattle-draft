namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyFuelCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Commands.CheckFuel"] = args => new CheckFuelCommand(IoC.Resolve<IFuelCheckable>("Adapters.IFuelCheckable", Target(args, "Commands.CheckFuel"))),
            ["Commands.BurnFuel"] = args => new BurnFuelCommand(IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", Target(args, "Commands.BurnFuel"))),
            ["Commands.Refuel"] = args => new RefuelCommand(IoC.Resolve<IRefuelable>("Adapters.IRefuelable", Target(args, "Commands.Refuel"))),
            ["Commands.TransactionalMacro"] = args => new TransactionalMacroCommand(args is [IEnumerable<ITransactionalOperation> operations]
                ? operations : throw new ArgumentException("Commands.TransactionalMacro expects one operation sequence.", nameof(args))),
            ["Specs.MoveWithFuel"] = args => args is []
                ? new[] { "Fuel.Transaction.Check", "Fuel.Transaction.Burn", "Fuel.Transaction.Move" }
                : throw new ArgumentException("Specs.MoveWithFuel expects no arguments.", nameof(args)),
            ["Fuel.Transaction.Check"] = args =>
            {
                var target = Target(args, "Fuel.Transaction.Check");
                var command = IoC.Resolve<ICommand>("Commands.CheckFuel", target);
                return new MoveWithFuelOperation(transaction => TransactionCoordinator.Apply(command, transaction));
            },
            ["Fuel.Transaction.Burn"] = args =>
            {
                var target = Target(args, "Fuel.Transaction.Burn");
                var fuel = IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", target);
                var command = IoC.Resolve<ICommand>("Commands.BurnFuel", target);
                return new MoveWithFuelOperation(transaction =>
                {
                    var original = fuel.Fuel;
                    transaction.OnRollback(() => { if (fuel.Fuel != original) fuel.Fuel = original; });
                    TransactionCoordinator.Apply(command, transaction);
                });
            },
            ["Fuel.Transaction.Move"] = args =>
            {
                var target = Target(args, "Fuel.Transaction.Move");
                var command = IoC.Resolve<ICommand>("Commands.Move", target);
                var moving = IoC.Resolve<IMoving>("Adapters.IMoving", target);
                return new MoveWithFuelOperation(transaction =>
                {
                    var original = moving.Position;
                    transaction.OnRollback(() => { if (!Equals(moving.Position, original)) moving.Position = original; });
                    TransactionCoordinator.Apply(command, transaction);
                });
            },
            ["Macro.MoveWithFuel"] = args =>
            {
                var target = Target(args, "Macro.MoveWithFuel");
                var operations = IoC.Resolve<string[]>("Specs.MoveWithFuel")
                    .Select(key => IoC.Resolve<ITransactionalOperation>(key, target)).ToArray();
                return IoC.Resolve<ICommand>("Commands.TransactionalMacro", (object)operations);
            }
        }).Execute();
    }

    private static object Target(object[] args, string key) => args is [{ } target]
        ? target : throw new ArgumentException($"{key} expects one non-null target.", nameof(args));
}
