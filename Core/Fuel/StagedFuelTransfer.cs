namespace SpaceBattle.Lib;

public sealed class StagedFuelTransfer : IFuelTransferable
{
    private readonly TransactionalGameItem _ledger;
    private readonly string _donorKey;
    private readonly string _recipientKey;
    private readonly int _capacity;
    private readonly int _amount;

    public StagedFuelTransfer(TransactionalGameItem ledger, string donorKey, string recipientKey, int capacity, int amount)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentException.ThrowIfNullOrWhiteSpace(donorKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientKey);
        if (StringComparer.Ordinal.Equals(donorKey, recipientKey))
            throw new ArgumentException("Fuel transfer requires distinct accounts.", nameof(recipientKey));
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        (_ledger, _donorKey, _recipientKey, _capacity, _amount) = (ledger, donorKey, recipientKey, capacity, amount);
    }

    public void Transfer() => _ledger.ExecuteInTransaction(new ActionCommand(Stage));

    private void Stage()
    {
        var donor = (int)_ledger.GetProperty(_donorKey);
        var recipient = (int)_ledger.GetProperty(_recipientKey);
        if (donor < _amount)
            throw new InvalidOperationException("Insufficient donor fuel.");
        if (recipient < 0 || recipient > _capacity || _amount > _capacity - recipient)
            throw new InvalidOperationException("Recipient cannot accept the fuel.");
        _ledger.SetProperty(_donorKey, donor - _amount);
        _ledger.SetProperty(_recipientKey, recipient + _amount);
    }
}