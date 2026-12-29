namespace SpaceBattle.Lib;

public sealed class AgentResponseBarrier
{
    private readonly object _gate = new();
    private readonly HashSet<string> _remaining = new(StringComparer.Ordinal);
    private readonly TaskCompletionSource<bool> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly long _generation;
    private bool _timedOut;
    private int _pending;

    public AgentResponseBarrier(string gameId, long generation, IEnumerable<string> agents, TimeSpan timeout,
        TimeProvider clock, Scope gameScope, ICommand wake)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        GameId = gameId;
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
        Completion = WaitAndWakeAsync(timeout, clock, new InSeparateScopeCommand(wake, gameScope));
    }

    public string GameId { get; }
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
            _pending--;
            if (_timedOut) return;
            if (!accepted) _remaining.Add(agent);
            if (_pending == 0 && _remaining.Count == 0) _finished.SetResult(true);
        }
    }

    private async Task<bool> WaitAndWakeAsync(TimeSpan timeout, TimeProvider clock, InSeparateScopeCommand wake)
    {
        try { await _finished.Task.WaitAsync(timeout, clock).ConfigureAwait(false); }
        catch (TimeoutException)
        {
            lock (_gate)
            {
                _timedOut = _finished.TrySetResult(false);
            }
        }
        var result = await _finished.Task.ConfigureAwait(false);
        wake.Execute();
        return result;
    }
}