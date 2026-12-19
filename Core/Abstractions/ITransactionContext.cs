namespace SpaceBattle.Lib;

public interface ITransactionContext
{
    void OnRollback(Action compensation);
}