namespace SpaceBattle.Lib;

internal sealed class MoveWithFuelOperation(Action<ITransactionContext> apply) : ITransactionalOperation
{
    public void Apply(ITransactionContext transaction) => apply(transaction);
}