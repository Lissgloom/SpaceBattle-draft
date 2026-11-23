namespace SpaceBattle.Lib;

public sealed class GameSessionContext : IGameSessionContext
{
    public string SessionId => Blueprint.SessionId;
    public GameSessionBlueprint Blueprint { get; }
    public object Scope { get; set; } = null!;
    public ISessionEntityStore Repository { get; set; } = null!;
    public ICommandContainer CommandQueue { get; set; } = null!;

    public GameSessionContext(GameSessionBlueprint blueprint)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        ArgumentException.ThrowIfNullOrWhiteSpace(blueprint.SessionId);
        Blueprint = blueprint;
    }
}
