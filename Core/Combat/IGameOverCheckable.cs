namespace SpaceBattle.Lib;

public sealed record GameOverResult(bool IsGameOver, string? Winner)
{
    public const string PropertyName = "outcome";
}

public interface IGameOverObserver
{
    void Notify(GameOverResult result);
}

public interface IGameOverCheckable
{
    IEnumerable<string> ActiveTeams { get; }
    void StageResult(GameOverResult result);
}
