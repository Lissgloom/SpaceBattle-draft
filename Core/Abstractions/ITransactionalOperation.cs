namespace SpaceBattle.Lib;

public interface ITransactionalOperation
{
    // Synchronous; the context must not escape execution of the transaction.
    void Apply(ITransactionContext transaction);
}