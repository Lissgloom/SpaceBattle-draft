namespace SpaceBattle.Lib;

public interface IAmmunition
{
    void WithRound(Action fire);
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

    public void WithRound(Action fire)
    {
        ArgumentNullException.ThrowIfNull(fire);
        lock (_gate)
        {
            if (_remaining == 0) throw new InvalidOperationException("No ammunition available.");
            _remaining--;
        }

        try { fire(); }
        catch
        {
            lock (_gate) _remaining++;
            throw;
        }
    }
}
