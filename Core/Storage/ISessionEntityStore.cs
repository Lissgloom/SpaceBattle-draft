namespace SpaceBattle.Lib;

public interface ISessionEntityStore
{
    void Save(string entityId, IGameItem entity);
    [System.ComponentModel.Description("Publish all entries atomically or restore previous values and remove new keys; if rollback fails, report the primary error first in AggregateException.")]
    void SaveBatch(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities);
    void Remove(string entityId);
    IGameItem Retrieve(string entityId);
}
