namespace SpaceBattle.Lib;

internal interface ISessionEntityBatchWriter
{
    void Stage(ISessionEntityStore store, IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities);
}

internal sealed class DirectSessionEntityBatchWriter : ISessionEntityBatchWriter
{
    public void Stage(ISessionEntityStore store, IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities) =>
        store.SaveBatch(entities);
}
