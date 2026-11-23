namespace SpaceBattle.Lib;

public interface ISessionEntityStore
{
    void Save(string entityId, IGameItem entity);
    void Remove(string entityId);
    IGameItem Retrieve(string entityId);
}
