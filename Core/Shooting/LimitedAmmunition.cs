namespace SpaceBattle.Lib;

public interface IAmmunition
{
    void WithRound(Action publishAtomically);
}

public sealed class LimitedAmmunition : IAmmunition
{
    private readonly object _gate = new();
    private int _remaining;

    public LimitedAmmunition(int rounds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rounds);
        _remaining = rounds;
    }

    public int Remaining
    {
        get { lock (_gate) return _remaining; }
    }

    public void WithRound(Action publishAtomically)
    {
        ArgumentNullException.ThrowIfNull(publishAtomically);
        lock (_gate)
        {
            if (_remaining == 0) throw new InvalidOperationException("No ammunition available.");
            _remaining--;
        }

        try { publishAtomically(); }
        catch
        {
            lock (_gate) _remaining++;
            throw;
        }
    }
}
