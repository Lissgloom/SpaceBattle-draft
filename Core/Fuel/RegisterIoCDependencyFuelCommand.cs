namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyFuelCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Strategies.Velocity"] = RegisterIoCDependencyVelocityStrategyCommand.Create,
            ["Fuel.Velocity.FromScalar"] = args => FuelGuard.Target(args, "Fuel.Velocity.FromScalar") is IReadOnlyGameItem item
                ? IoC.Resolve<Vector>("Strategies.Velocity", item.GetProperty("Angle"), item.GetProperty("Speed"))
                : throw new ArgumentException("Expected a game item.", nameof(args)),
            ["Commands.CheckFuel"] = args => new CheckFuelCommand(IoC.Resolve<IFuelCheckable>("Adapters.IFuelCheckable", FuelGuard.Target(args, "Commands.CheckFuel"))),
            ["Commands.BurnFuel"] = args => new BurnFuelCommand(IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", FuelGuard.Target(args, "Commands.BurnFuel"))),
            ["Commands.Refuel"] = args => new RefuelCommand(IoC.Resolve<IRefuelable>("Adapters.IRefuelable", FuelGuard.Target(args, "Commands.Refuel"))),
            ["Commands.TransferFuel"] = args => new TransferFuelCommand(IoC.Resolve<IFuelTransferable>("Adapters.IFuelTransferable", FuelGuard.Target(args, "Commands.TransferFuel"))),
            [RegisterIoCDependencyTransactionalMacroCommand.Key] = RegisterIoCDependencyTransactionalMacroCommand.Create,
            ["Specs.MoveWithFuel"] = args => args is []
                ? new[] { "Fuel.Transaction.Check", "Fuel.Transaction.Burn", "Fuel.Transaction.Move" }
                : throw new ArgumentException("Specs.MoveWithFuel expects no arguments.", nameof(args)),
            ["Fuel.Transaction.Check"] = args =>
            {
                var target = FuelGuard.Target(args, "Fuel.Transaction.Check");
                var command = IoC.Resolve<ICommand>("Commands.CheckFuel", target);
                return new MoveWithFuelOperation(transaction => TransactionCoordinator.Apply(command, transaction));
            },
            ["Fuel.Transaction.Burn"] = args =>
            {
                var target = FuelGuard.Target(args, "Fuel.Transaction.Burn");
                var fuel = IoC.Resolve<IFuelBurnable>("Adapters.IFuelBurnable", target);
                var command = IoC.Resolve<ICommand>("Commands.BurnFuel", target);
                return FuelTargetPlan.For(target).Step(command, () => fuel.Fuel, value => fuel.Fuel = value);
            },
            ["Fuel.Transaction.Move"] = args =>
            {
                var target = FuelGuard.Target(args, "Fuel.Transaction.Move");
                var motion = FuelMotion.Bind(target);
                var command = IoC.Resolve<ICommand>("Commands.Move", motion.Argument);
                return FuelTargetPlan.For(target).Step(command, () => motion.Role.Position, value => motion.Role.Position = value);
            },
            ["Macro.MoveWithFuel"] = args =>
            {
                var target = FuelGuard.Target(args, "Macro.MoveWithFuel");
                return FuelTargetPlan.For(target).Build(target, CreatePlan);
            }
        }).Execute();
    }

    private static ICommand CreatePlan(object target)
    {
        var operations = IoC.Resolve<string[]>("Specs.MoveWithFuel")
            .Select(key => IoC.Resolve<ITransactionalOperation>(key, target)).ToArray();
        return IoC.Resolve<ICommand>(RegisterIoCDependencyTransactionalMacroCommand.Key, (object)operations);
    }
}
