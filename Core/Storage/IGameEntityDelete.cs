namespace SpaceBattle.Lib;

public interface IGameEntityDelete
{
    IGameEntityRemover Repository { get; }
    string EntityId { get; }
}
