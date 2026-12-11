namespace SpaceBattle.Lib;
public sealed class MacroCommand : ICommand
{
    private readonly ICommand[] _commands;

    public MacroCommand(IEnumerable<ICommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands.ToArray();
        foreach (var command in _commands)
            if (command is null)
                throw new ArgumentException("Command sequence must not contain null elements.", nameof(commands));
    }
    public void Execute() { foreach (var command in _commands) command.Execute(); }

    internal void ApplyWithin(ITransactionContext context)
    {
        foreach (var command in _commands) TransactionCoordinator.Apply(command, context);
    }
}
