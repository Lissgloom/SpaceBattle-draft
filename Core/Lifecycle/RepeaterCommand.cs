namespace SpaceBattle.Lib;

public sealed class RepeaterCommand : ICommand
{
    private readonly ICommand _step;
    private readonly ICommandReceiver _receiver;
    private readonly CommandInjectableCommand _entry;
    private readonly object _gate = new();
    private int _remaining;
    private bool _inFlight;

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
        lock (_gate)
        {
            if (_inFlight) throw new InvalidOperationException("A repeat attempt is already running.");
            if (_remaining <= 0 || !_entry.Targets(this)) return;
            _remaining--;
            _inFlight = true;
        }

        bool hasRemaining;
        try { _step.Execute(); }
        finally
        {
            lock (_gate)
            {
                hasRemaining = _remaining > 0;
                _inFlight = false;
            }
        }

        if (hasRemaining && _entry.Targets(this)) _receiver.Receive(_entry);
    }
}