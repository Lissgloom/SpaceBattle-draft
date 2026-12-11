namespace SpaceBattle.Lib;

public sealed class RepeaterCommand : ICommand
{
    private readonly ICommand _step;
    private readonly ICommandReceiver _receiver;
    private readonly CommandInjectableCommand _entry;
    private int _remaining;

    internal bool UsesEntry(ICommand entry) => ReferenceEquals(_entry, entry);

    public RepeaterCommand(ICommand step, ICommandReceiver receiver, CommandInjectableCommand entry, int repetitions)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(receiver);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentOutOfRangeException.ThrowIfNegative(repetitions);
        _step = step;
        _receiver = receiver;
        _entry = entry;
        _remaining = repetitions;
    }

    public void Execute()
    {
        if (_remaining == 0) return;
        _step.Execute();
        if (--_remaining > 0 && _entry.Targets(this)) _receiver.Receive(_entry);
    }
}