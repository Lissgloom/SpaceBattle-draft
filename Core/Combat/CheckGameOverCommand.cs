namespace SpaceBattle.Lib;

public sealed class CheckGameOverCommand : ICommand
{
    private readonly IGameOverCheckable _target;
    public CheckGameOverCommand(IGameOverCheckable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { var teams = _target.ActiveTeams; ArgumentNullException.ThrowIfNull(teams); var remaining = teams.Distinct(StringComparer.Ordinal).Take(2).ToArray(); _target.IsGameOver = remaining.Length < 2; _target.Winner = remaining.Length == 1 ? remaining[0] : null; }
}
