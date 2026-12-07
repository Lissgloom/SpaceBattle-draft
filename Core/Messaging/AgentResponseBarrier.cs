namespace SpaceBattle.Lib;

public sealed class AgentResponseBarrier
{
    private readonly object _gate = new();
    private readonly HashSet<string> _remaining = new(StringComparer.Ordinal);
    private readonly TaskCompletionSource<bool> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly long _generation;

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

    // True means all replies arrived; false means timeout. Wake may fail and fault this task.
    public Task<bool> Completion { get; }

    public bool Record(long generation, string agent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agent);
        lock (_gate)
        {
            if (generation != _generation || _finished.Task.IsCompleted || !_remaining.Remove(agent)) return false;
            if (_remaining.Count == 0) _finished.SetResult(true);
            return true;
        }
    }

    private async Task<bool> WaitAndWakeAsync(TimeSpan timeout, TimeProvider clock, ICommand wake)
    {
        try { await _finished.Task.WaitAsync(timeout, clock).ConfigureAwait(false); }
        catch (TimeoutException)
        {
            lock (_gate) _finished.TrySetResult(false);
        }
        wake.Execute();
        return await _finished.Task.ConfigureAwait(false);
    }
}