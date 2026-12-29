namespace SpaceBattle.Lib;

public sealed class PopulateSessionEntitiesBuildCommand : ICommand, ITransactionalOperation
{
    private readonly ISessionEntitiesBuildable _target;
    public PopulateSessionEntitiesBuildCommand(ISessionEntitiesBuildable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute()
    {
        SessionBuildTransaction standalone = null!;
        TransactionCoordinator.Execute(
            context => Apply(standalone = new SessionBuildTransaction(context)),
            () => standalone.Publish());
    }

    public void Apply(ITransactionContext transaction) => _target.PopulateEntities(transaction);
}
