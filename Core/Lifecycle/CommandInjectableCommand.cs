namespace SpaceBattle.Lib;

public class CommandInjectableCommand : ICommand, ICommandInjectable
{
    private readonly object _gate = new();
    private readonly ICommand _stopped = new EmptyCommand();
    private ICommand? _command;

    internal bool Targets(ICommand command) => ReferenceEquals(Volatile.Read(ref _command), command);

    public void Inject(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        lock (_gate)
        {
            if (ReferenceEquals(_command, _stopped))
                throw new InvalidOperationException("The proxy is stopped. A new start requires a fresh proxy.");
            Volatile.Write(ref _command, command);
        }
    }

    public void Deactivate()
    {
        lock (_gate) Volatile.Write(ref _command, _stopped);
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
