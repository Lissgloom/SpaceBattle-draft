namespace SpaceBattle.Lib;

public interface ICombatTurnSession
{
    GameOverResult Execute(ICommand turn);
}

public sealed class CombatTurnSession(TransactionalGameItem journal, IGameOverCheckCommand outcome) : ICombatTurnSession
{
    public GameOverResult Execute(ICommand turn)
    {
        GameOverResult result = null!;
        journal.ExecuteInTransaction(new MacroCommand([turn, new ActionCommand(() =>
        {
            result = outcome.EvaluateAndStage();
            if (!ReferenceEquals(result, journal.GetProperty(GameOverResult.PropertyName)))
                throw new InvalidOperationException("The turn must stage its own game-over result.");
        })]));
        return result;
    }
}
