namespace SpaceBattle.Lib;

internal sealed class StagedFuelMacroCommand(TransactionalGameItem item, ICommand plan) : ICommand, ITransactionalOperation
{
    public void Execute() => item.ExecuteInTransaction(plan);
    public void Apply(ITransactionContext transaction) => TransactionCoordinator.Apply(plan, transaction);
}