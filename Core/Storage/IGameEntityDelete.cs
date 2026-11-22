namespace SpaceBattle.Lib;

public interface IGameEntityDelete
{
    IGameRepository Repository { get; }
    string EntityId { get; }
}
