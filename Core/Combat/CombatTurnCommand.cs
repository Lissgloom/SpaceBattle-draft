namespace SpaceBattle.Lib;

public sealed class CombatNotificationException(Exception cause)
    : Exception("The combat turn committed, but notification failed.", cause);

public interface ICombatTurnContext
{
    ICombatTurnSession Session { get; }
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
        var observer = _context.Observer;
        var result = _context.Session.Execute(turn);
        try { observer?.Notify(result); }
        catch (Exception error) { throw new CombatNotificationException(error); }
    }
}