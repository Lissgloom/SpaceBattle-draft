namespace SpaceBattle.Lib;

public class CommandInjectableCommand : ICommand, ICommandInjectable
{
    private ICommand? _command;

    internal bool Targets(ICommand command) => ReferenceEquals(Volatile.Read(ref _command), command);

    public void Inject(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        Interlocked.Exchange(ref _command, command);
    }

    public void Execute()
    {
        var command = Volatile.Read(ref _command);
        if (command is null)
        {
            throw new InvalidOperationException("Command was not injected.");
        }

        command.Execute();
    }
}
