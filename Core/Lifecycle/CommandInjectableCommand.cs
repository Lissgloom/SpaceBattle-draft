namespace SpaceBattle.Lib;

public class CommandInjectableCommand : ICommand, ICommandInjectable
{
    private ICommand? _command;

    public void Inject(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _command = command;
    }

    public void Execute()
    {
        if (_command is null)
        {
            throw new InvalidOperationException("Command was not injected.");
        }

        _command.Execute();
    }
}
