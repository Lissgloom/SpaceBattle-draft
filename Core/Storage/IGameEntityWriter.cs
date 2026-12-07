namespace SpaceBattle.Lib;
public interface IGameEntityWriter
{
    void Save(string entityId, IGameItem entity);
    void SaveAndPublish(string entityId, IGameItem entity, Action publish);
    void Update(string entityId, IGameItem entity);
}
