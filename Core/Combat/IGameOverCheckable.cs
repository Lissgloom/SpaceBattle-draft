namespace SpaceBattle.Lib;

public sealed record GameOverResult(bool IsGameOver, string? Winner);

public interface IGameOverCheckable
{
    IEnumerable<string> ActiveTeams { get; }
    void Publish(GameOverResult result);
}
