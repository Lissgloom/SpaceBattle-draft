namespace SpaceBattle.Lib;

public interface IGameSessionContext
{
    string SessionId { get; }
    Scope Scope { get; set; }
    ISessionEntityStore Repository { get; set; }
    ICommandContainer CommandQueue { get; set; }
    GameSessionBlueprint Blueprint { get; }
}
