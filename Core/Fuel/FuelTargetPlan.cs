namespace SpaceBattle.Lib;

internal abstract class FuelTargetPlan
{
    public static FuelTargetPlan For(object target)
    {
        (Type Contract, Func<FuelTargetPlan> Create)[] plans =
        [
            (typeof(TransactionalGameItem), () => new SharedPlan((TransactionalGameItem)target)),
            (typeof(IAtomicGameItem), () => new AtomicPlan()),
            (typeof(object), () => new PlainPlan())
        ];
        return plans.First(plan => plan.Contract.IsInstanceOfType(target)).Create();
    }

    public virtual ICommand Build(object target, Func<object, ICommand> create) => create(target);

    public virtual ITransactionalOperation Step(ICommand command) =>
        new MoveWithFuelOperation(transaction => TransactionCoordinator.Apply(command, transaction));

    public virtual ITransactionalOperation Step<T>(ICommand command, Func<T> read, Action<T> write) => Step(command);

    private sealed class PlainPlan : FuelTargetPlan
    {
        public override ITransactionalOperation Step<T>(ICommand command, Func<T> read, Action<T> write) =>
            new MoveWithFuelOperation(transaction =>
            {
                var original = read();
                transaction.OnRollback(() =>
                {
                    if (!Equals(read(), original)) write(original);
                });
                TransactionCoordinator.Apply(command, transaction);
            });
    }

    private sealed class AtomicPlan : FuelTargetPlan
    {
        public override ICommand Build(object target, Func<object, ICommand> create)
        {
            var journal = new TransactionalGameItem((IAtomicGameItem)target);
            return new StagedFuelMacroCommand(journal, create(journal), shared: false);
        }

        public override ITransactionalOperation Step(ICommand command) =>
            new MoveWithFuelOperation(_ => throw new InvalidOperationException(
                "Atomic fuel steps require an active TransactionalGameItem transaction. Use Macro.MoveWithFuel for a raw IAtomicGameItem."));
    }

    private sealed class SharedPlan(TransactionalGameItem item) : FuelTargetPlan
    {
        public override ICommand Build(object target, Func<object, ICommand> create) =>
            new StagedFuelMacroCommand(item, create(target), shared: true);

        public override ITransactionalOperation Step<T>(ICommand command, Func<T> read, Action<T> write) =>
            new MoveWithFuelOperation(transaction =>
            {
                item.RequireWritableTransaction();
                var previous = read();
                transaction.OnRollback(() =>
                {
                    try { item.RequireWritableTransaction(); }
                    catch (InvalidOperationException) { return; }
                    write(previous);
                });
                TransactionCoordinator.Apply(command, transaction);
            });

        public override ITransactionalOperation Step(ICommand command) =>
            new MoveWithFuelOperation(transaction =>
            {
                item.RequireWritableTransaction();
                TransactionCoordinator.Apply(command, transaction);
            });
    }
}
