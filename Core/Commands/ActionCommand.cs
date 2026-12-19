namespace SpaceBattle.Lib;
public sealed class ActionCommand : ICommand
{
    private readonly Action _action;
    public ActionCommand(Action action) { ArgumentNullException.ThrowIfNull(action); _action = action; }
    public void Execute() => _action();
}
