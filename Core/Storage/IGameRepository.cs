namespace SpaceBattle.Lib;

public interface IGameRepository
{
    void Save(string entityId, IGameItem entity);
    void Remove(string entityId);
    IGameItem Retrieve(string entityId);
}
