namespace SpaceBattle.Lib;

public sealed class AgentResponseBarrier
{
    private readonly object _gate = new();
    private readonly HashSet<string> _remaining = new(StringComparer.Ordinal);
    private readonly TaskCompletionSource<bool> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly long _generation;
    private bool _timedOut;
    private int _pending;

    public AgentResponseBarrier(long generation, IEnumerable<string> agents, TimeSpan timeout,
        TimeProvider clock, ICommand wake)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(generation);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(timeout.TotalMilliseconds, uint.MaxValue - 1d);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(wake);
        foreach (var agent in agents)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(agent);
            _remaining.Add(agent);
        }
        _generation = generation;
        if (_remaining.Count == 0) _finished.SetResult(true);
        Completion = WaitAndWakeAsync(timeout, clock, wake);
    }

    public Task<bool> Completion { get; }

    public bool Record(long generation, string agent)
    {
        lock (_gate)
        {
            if (!TryReserve(generation, agent)) return false;
            Complete(agent, true);
            return true;
        }
    }

    internal bool TryReserve(long generation, string agent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agent);
        lock (_gate)
        {
            if (generation != _generation || _timedOut || !_remaining.Remove(agent)) return false;
            _pending++;
            return true;
        }
    }

    internal void Complete(string agent, bool accepted)
    {
        lock (_gate)
        {
            if (!accepted) _remaining.Add(agent);
            _pending--;
            FinishIfReady();
        }
    }

    private void FinishIfReady()
    {
        if (_pending != 0) return;
        if (_timedOut) _finished.TrySetResult(false);
        else if (_remaining.Count == 0) _finished.SetResult(true);
    }

    private async Task<bool> WaitAndWakeAsync(TimeSpan timeout, TimeProvider clock, ICommand wake)
    {
        try { await _finished.Task.WaitAsync(timeout, clock).ConfigureAwait(false); }
        catch (TimeoutException)
        {
            lock (_gate)
            {
                _timedOut = true;
                FinishIfReady();
            }
        }
        var result = await _finished.Task.ConfigureAwait(false);
        wake.Execute();
        return result;
    }
}