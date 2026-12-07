namespace SpaceBattle.Lib;

public interface ICombatTurnContext
{
    TransactionalGameItem Item { get; }
    IReadOnlyList<ICommand> Steps { get; }
}

public sealed class CombatTurnCommand : ICommand
{
    private readonly ICombatTurnContext _context;

    public CombatTurnCommand(ICombatTurnContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute() => _context.Item.ExecuteInTransaction(new MacroCommand(_context.Steps));
}