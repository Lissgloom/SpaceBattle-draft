namespace SpaceBattle.Lib;

public class StopCommand : ICommand
{
    private readonly IStoppable _stoppable;

    public StopCommand(IStoppable stoppable)
    {
        ArgumentNullException.ThrowIfNull(stoppable);
        _stoppable = stoppable;
    }

    public void Execute()
    {
        var active = _stoppable.ActiveCommand
            ?? throw new InvalidOperationException("Long-running command has not been started.");

        var replacement = _stoppable.ReplacementCommand;
        ArgumentNullException.ThrowIfNull(replacement);

        active.Inject(replacement);
        _stoppable.ActiveCommand = null;
    }
}
