namespace SpaceBattle.Lib;

public sealed class CheckGameOverCommand : ICommand
{
    private readonly IGameOverCheckable _target;
    public CheckGameOverCommand(IGameOverCheckable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() => EvaluateAndStage();

    internal GameOverResult EvaluateAndStage()
    {
        var teams = _target.ActiveTeams;
        ArgumentNullException.ThrowIfNull(teams);
        var remaining = new HashSet<string>(StringComparer.Ordinal);
        foreach (var team in teams)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(team);
            remaining.Add(team);
        }
        var result = new GameOverResult(remaining.Count < 2, remaining.Count == 1 ? remaining.Single() : null);
        _target.StageResult(result);
        return result;
    }
}
