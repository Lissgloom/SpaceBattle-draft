namespace SpaceBattle.Lib;

internal sealed class StagedFuelMacroCommand(TransactionalGameItem item, ICommand plan, bool shared) : ICommand, ITransactionalOperation
{
    public void Execute() => item.ExecuteInTransaction(plan);
    public void Apply(ITransactionContext transaction)
    {
        if (!shared) throw new InvalidOperationException("Nested fuel movement requires a shared transactional game item.");
        item.RequireWritableTransaction();
        TransactionCoordinator.Apply(plan, transaction);
    }
}