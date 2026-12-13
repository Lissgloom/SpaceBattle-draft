namespace SpaceBattle.Lib;
public sealed class MacroCommand : ICommand
{
    private readonly ICommand[] _commands;
    private readonly Scope? _scope;

    public MacroCommand(IEnumerable<ICommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands.ToArray();
        foreach (var command in _commands)
            if (command is null)
                throw new ArgumentException("Command sequence must not contain null elements.", nameof(commands));
    }
    private MacroCommand(ICommand[] commands, Scope scope) => (_commands, _scope) = (commands, scope);

    internal MacroCommand WithScope(Scope scope) => new(_commands, scope);

    public void Execute() => Run(static command => command.Execute());

    internal void ApplyWithin(ITransactionContext context) => Run(command => TransactionCoordinator.Apply(command, context));

    private void Run(Action<ICommand> execute)
    {
        if (_scope is null)
        {
            foreach (var command in _commands) execute(command);
            return;
        }

        var executionScope = _scope.CreateMacroExecutionScope(IoC.Resolve<Scope>("Scopes.Current"));
        foreach (var command in _commands)
            new InSeparateScopeCommand(new ActionCommand(() => execute(command)), executionScope).Execute();
    }
}
