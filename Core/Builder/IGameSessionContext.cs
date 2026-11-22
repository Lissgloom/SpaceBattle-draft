namespace SpaceBattle.Lib;

public interface IGameSessionContext
{
    string SessionId { get; }
    object Scope { get; set; }
    IGameRepository Repository { get; set; }
    ICommandContainer CommandQueue { get; set; }
    GameSessionBlueprint Blueprint { get; }
}
