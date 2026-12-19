namespace SpaceBattle.Lib;

public interface IQueuedLifecycle
{
    void Bind(ICommand entry, Action complete);
}

public sealed class RepeaterCommand : ICommand, IQueuedLifecycle
{
    private readonly ICommand _step;
    private readonly ICommandReceiver _receiver;
    private readonly CommandInjectableCommand _entry;
    private readonly object _gate = new();
    private int _remaining;
    private bool _inFlight;

    private Action _complete = () => { };

    void IQueuedLifecycle.Bind(ICommand entry, Action complete)
    {
        if (!ReferenceEquals(_entry, entry))
            throw new ArgumentException("The repeater must schedule the same proxy.");
        _complete = complete;
    }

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
        bool run;
        lock (_gate)
        {
            if (_inFlight) throw new InvalidOperationException("A repeat attempt is already running.");
            if (!_entry.Targets(this)) return;
            run = _remaining > 0;
            if (run) _remaining--;
            _inFlight = true;
        }

        var scheduled = false;
        try
        {
            if (run) _step.Execute();
            if (_remaining > 0 && _entry.Targets(this))
            {
                _receiver.Receive(_entry);
                scheduled = true;
            }
        }
        finally
        {
            lock (_gate)
            {
                if (!scheduled) _entry.Deactivate();
                _inFlight = false;
            }
            if (!scheduled) _complete();
        }
    }
}
