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
        var active = _stoppable.ActiveCommand;
        if (active is null) return;

        active.Deactivate();
        _stoppable.ActiveCommand = null;
    }
}
