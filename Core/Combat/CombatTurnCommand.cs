namespace SpaceBattle.Lib;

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
        var plan = new MacroCommand(steps);
        var item = _context.Item;
        var observer = _context.Observer;
        item.ExecuteInTransaction(plan);
        observer?.Notify((GameOverResult)item.GetProperty(GameOverResult.PropertyName));
    }
}