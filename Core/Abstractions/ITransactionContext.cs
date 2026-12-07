namespace SpaceBattle.Lib;

public interface ITransactionContext
{
    // Register compensation before the corresponding mutation; it must tolerate partial application.
    void OnRollback(Action compensation);
}