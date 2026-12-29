namespace SpaceBattle.Lib;

internal interface ISessionEntityBatchWriter
{
    void Stage(ITransactionContext transaction, ISessionEntityStore store,
        IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities);
}

internal sealed class DirectSessionEntityBatchWriter : ISessionEntityBatchWriter
{
    public void Stage(ITransactionContext transaction, ISessionEntityStore store,
        IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
    {
        var standalone = transaction as SessionBuildTransaction
            ?? throw new InvalidOperationException("External population requires deferred batch publication.");
        standalone.Stage(transaction, store, entities);
    }
}
