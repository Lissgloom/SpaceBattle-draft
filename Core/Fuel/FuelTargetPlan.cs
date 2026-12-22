namespace SpaceBattle.Lib;

internal class FuelTargetPlan
{
    public static FuelTargetPlan For(object target)
    {
        (Type Contract, Func<FuelTargetPlan> Create)[] plans =
        [
            (typeof(TransactionalGameItem), () => new SharedPlan()),
            (typeof(IAtomicGameItem), () => new AtomicPlan()),
            (typeof(object), () => new FuelTargetPlan())
        ];
        return plans.First(plan => plan.Contract.IsInstanceOfType(target)).Create();
    }

    public virtual ICommand Build(object target, Func<object, ICommand> create) => create(target);

    public virtual ITransactionalOperation Step<T>(ICommand command, Func<T> read, Action<T> write) =>
        new MoveWithFuelOperation(transaction =>
        {
            var original = read();
            transaction.OnRollback(() =>
            {
                if (!Equals(read(), original)) write(original);
            });
            TransactionCoordinator.Apply(command, transaction);
        });

    private sealed class AtomicPlan : FuelTargetPlan
    {
        public override ICommand Build(object target, Func<object, ICommand> create)
        {
            var journal = new TransactionalGameItem((IAtomicGameItem)target);
            return new StagedFuelMacroCommand(journal, create(journal), shared: false);
        }
    }

    private sealed class SharedPlan : FuelTargetPlan
    {
        public override ICommand Build(object target, Func<object, ICommand> create) =>
            new StagedFuelMacroCommand((TransactionalGameItem)target, create(target), shared: true);

        public override ITransactionalOperation Step<T>(ICommand command, Func<T> read, Action<T> write) =>
            new MoveWithFuelOperation(transaction => TransactionCoordinator.Apply(command, transaction));
    }
}
