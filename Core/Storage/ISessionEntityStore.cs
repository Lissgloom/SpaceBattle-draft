namespace SpaceBattle.Lib;

public interface ISessionEntityStore
{
    void Save(string entityId, IGameItem entity);
    void SaveBatch(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities);
    void Remove(string entityId);
    IGameItem Retrieve(string entityId);
}
