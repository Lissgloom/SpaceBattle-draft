namespace SpaceBattle.Lib;

public interface IGameEntityCreate
{
    IGameEntityWriter Repository { get; }
    string EntityId { get; set; }
    IGameItem Entity { get; }
}
