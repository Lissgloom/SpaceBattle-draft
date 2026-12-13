namespace SpaceBattle.Lib;

public sealed class CombatNotificationException(Exception cause)
    : Exception("The combat turn committed, but notification failed.", cause);

public interface ICombatTurnContext
{
    TransactionalGameItem Item { get; }
    IReadOnlyList<ICommand> Steps { get; }
    IGameOverObserver? Observer { get; }
}

public sealed class CombatTurnCommand : ICommand
{
    private readonly ICombatTurnContext _context;

    public CombatTurnCommand(ICombatTurnContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var steps = _context.Steps;
        if (steps.Count == 0) throw new ArgumentException("Combat turn plan must not be empty.", nameof(steps));
        var turn = new MacroCommand(steps);
        var item = _context.Item;
        var observer = _context.Observer;
        GameOverResult result = null!;
        var plan = new MacroCommand([turn, new ActionCommand(() =>
        {
            if (observer is not null) result = (GameOverResult)item.GetProperty(GameOverResult.PropertyName);
        })]);
        item.ExecuteInTransaction(plan);
        try { observer?.Notify(result); }
        catch (Exception error) { throw new CombatNotificationException(error); }
    }
}