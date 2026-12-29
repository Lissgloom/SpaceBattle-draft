namespace SpaceBattle.Lib;

public interface IFuelTransferable
{
    void Transfer();
}

public sealed class TransferFuelCommand : ICommand
{
    private readonly IFuelTransferable _transfer;

    public TransferFuelCommand(IFuelTransferable transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        _transfer = transfer;
    }

    public void Execute() => _transfer.Transfer();
}