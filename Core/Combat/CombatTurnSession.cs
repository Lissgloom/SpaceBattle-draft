namespace SpaceBattle.Lib;

public interface ICombatTurnSession
{
    GameOverResult Execute(ICommand turn);
}

public sealed class CombatTurnSession(TransactionalGameItem journal, IGameOverCheckCommand outcome) : ICombatTurnSession
{
    public GameOverResult Execute(ICommand turn)
    {
        GameOverResult? previous = null;
        GameOverResult result = null!;
        journal.ExecuteInTransaction(new MacroCommand([
            new ActionCommand(() => previous = ReadPrevious()),
            turn,
            new ActionCommand(() =>
            {
                result = outcome.EvaluateAndStage();
                CombatGuard.RequireFreshResult(result, previous, journal);
            })
        ]));
        return result;
    }

    private GameOverResult? ReadPrevious()
    {
        try { return journal.GetProperty(GameOverResult.PropertyName) as GameOverResult; }
        catch (KeyNotFoundException) { return null; }
    }
}
