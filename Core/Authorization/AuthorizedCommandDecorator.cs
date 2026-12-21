namespace SpaceBattle.Lib;

public sealed class AuthorizedCommandDecorator : ICommand, ITransactionalOperation
{
    private readonly CheckPermissionCommand _permission;
    private readonly ICommand _inner;

    public AuthorizedCommandDecorator(ICommand inner, IPermissionCheckContext context)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(context);
        _inner = inner;
        _permission = new CheckPermissionCommand(context);
    }

    public void Apply(ITransactionContext transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        _permission.Execute();
        TransactionCoordinator.Apply(_inner, transaction);
    }

    public void Execute()
    {
        _permission.Execute();
        _inner.Execute();
    }
}