namespace SpaceBattle.Lib;

public interface ITransactionalOperation
{
    void Apply(ITransactionContext transaction);
}