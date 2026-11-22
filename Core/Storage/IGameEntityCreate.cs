namespace SpaceBattle.Lib;

public interface IGameEntityCreate
{
    IGameRepository Repository { get; }
    string EntityId { get; set; }
    IGameItem Entity { get; }
}
