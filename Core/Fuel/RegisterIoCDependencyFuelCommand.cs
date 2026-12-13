namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyFuelCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Strategies.Velocity"] = RegisterIoCDependencyVelocityStrategyCommand.Create,
            ["Fuel.Velocity.FromScalar"] = args => Target(args, "Fuel.Velocity.FromScalar") is IReadOnlyGameItem item
                ? IoC.Resolve<Vector>("Strategies.Velocity", item.GetProperty("Angle"), item.GetProperty("Speed"))
                : throw new ArgumentException("Expected a game item.", nameof(args)),
            ["Commands.CheckFuel"] = args => new CheckFuelCommand(IoC.Resolve<IFuelCheckable>("Adapters.IFuelCheckable", Target(args, "Commands.CheckFuel"))),
            ["Commands.BurnFuel"] = args => new BurnFuelCommand(IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", Target(args, "Commands.BurnFuel"))),
            ["Commands.Refuel"] = args => new RefuelCommand(IoC.Resolve<IRefuelable>("Adapters.IRefuelable", Target(args, "Commands.Refuel"))),
            ["Commands.TransferFuel"] = args => new TransferFuelCommand(IoC.Resolve<IFuelTransferable>("Adapters.IFuelTransferable", Target(args, "Commands.TransferFuel"))),
            [RegisterIoCDependencyTransactionalMacroCommand.Key] = RegisterIoCDependencyTransactionalMacroCommand.Create,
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
                var moving = target is IGameItem item && HasScalarSpeed(item)
                    ? new ScalarFuelMotion(item, () => IoC.Resolve<Vector>("Fuel.Velocity.FromScalar", item))
                    : IoC.Resolve<IMoving>("Adapters.IMoving", target);
                var command = moving is ScalarFuelMotion ? new MoveFromScalarCommand(moving) : IoC.Resolve<ICommand>("Commands.Move", target);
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
                var staged = target as TransactionalGameItem;
                if (target is IAtomicGameItem atomic) staged = new TransactionalGameItem(atomic);
                var operations = IoC.Resolve<string[]>("Specs.MoveWithFuel")
                    .Select(key => IoC.Resolve<ITransactionalOperation>(key, staged ?? target)).ToArray();
                var plan = IoC.Resolve<ICommand>(RegisterIoCDependencyTransactionalMacroCommand.Key, (object)operations);
                return staged is null ? plan : new StagedFuelMacroCommand(staged, plan, ReferenceEquals(staged, target));
            }
        }).Execute();
    }

    private static bool HasScalarSpeed(IGameItem item)
    {
        try { item.GetProperty("Speed"); return true; }
        catch (KeyNotFoundException) { return false; }
    }

    private static object Target(object[] args, string key) => args is [{ } target]
        ? target : throw new ArgumentException($"{key} expects one non-null target.", nameof(args));
}
