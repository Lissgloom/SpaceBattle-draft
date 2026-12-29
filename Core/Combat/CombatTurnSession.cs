namespace SpaceBattle.Lib;

public interface ICombatTurnSession
{
    GameOverResult Execute(ICommand turn);
}

public sealed class CombatTurnSession : ICombatTurnSession
{
    private readonly TransactionalGameItem _journal;
    private readonly IGameOverCheckCommand _outcome;

    public CombatTurnSession(TransactionalGameItem journal, IGameOverCheckCommand outcome)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(outcome);
        _journal = journal;
        _outcome = outcome;
    }

    public GameOverResult Execute(ICommand turn)
    {
        GameOverResult? previous = null;
        GameOverResult result = null!;
        _journal.ExecuteInTransaction(new MacroCommand([
            new ActionCommand(() => previous = ReadPrevious()),
            turn,
            new ActionCommand(() =>
            {
                result = _outcome.EvaluateAndStage();
                CombatGuard.RequireFreshResult(result, previous, _journal);
            })
        ]));
        return result;
    }

    private GameOverResult? ReadPrevious()
    {
        try { return _journal.GetProperty(GameOverResult.PropertyName) as GameOverResult; }
        catch (KeyNotFoundException) { return null; }
    }
}
