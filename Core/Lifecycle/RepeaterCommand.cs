namespace SpaceBattle.Lib;

// All executions and lifecycle changes belong to the same actor.
public sealed class RepeaterCommand : ICommand
{
    private readonly ICommand _step;
    private readonly ICommandReceiver _receiver;
    private readonly ICommand _entry;
    private int _remaining;

    public RepeaterCommand(ICommand step, ICommandReceiver receiver, CommandInjectableCommand entry, int repetitions)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(receiver);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(repetitions);
        _step = step;
        _receiver = receiver;
        _entry = entry;
        _remaining = repetitions;
    }

    public void Execute()
    {
        if (_remaining == 0) return;
        _step.Execute();
        if (--_remaining > 0) _receiver.Receive(_entry);
    }
}