namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyShootCommand : ICommand
{
    public void Execute()
    {
        var registry = new ProjectileRegistry();
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Shooting.Registry"] = args => args is [] ? registry
                : throw new ArgumentException("Shooting.Registry expects no arguments.", nameof(args)),
            ["Shooting.Initializer"] = args => args is [Guid id] ? new ProjectileInitializer(registry, id)
                : throw new ArgumentException("Shooting.Initializer expects one GUID.", nameof(args)),
            ["Commands.Fire"] = args => args is [{ } target] ? new FireCommand(IoC.Resolve<IShootable>("Adapters.IShootable", target))
                : throw new ArgumentException("Commands.Fire expects one non-null target.", nameof(args)),
            ["Commands.FireWithAmmo"] = CreateLimitedFire
        }, rejectExisting: true).Execute();
    }

    private static ICommand CreateLimitedFire(object[] args)
    {
        if (args is not [{ } target])
            throw new ArgumentException("Commands.FireWithAmmo expects one non-null target.", nameof(args));
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        var ammo = IoC.Resolve<IAmmunition>("Adapters.IAmmunition", target);
        return new LimitedFire(ammo, action => new InSeparateScopeCommand(
            new ActionCommand(() => action(IoC.Resolve<ICommand>("Commands.Fire", target))), scope).Execute());
    }

    private sealed class LimitedFire(IAmmunition ammo, Action<Action<ICommand>> dispatch)
        : ICommand, ITransactionalOperation
    {
        public void Execute() => ammo.WithRound(() => dispatch(command => command.Execute()));

        public void Apply(ITransactionContext transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            if (ammo is not IRefundableAmmunition refundable)
                throw new NotSupportedException("Transactional fire requires refundable ammunition.");
            ammo.WithRound(() =>
            {
                dispatch(command =>
                {
                    if (command is not ITransactionalOperation shot)
                        throw new NotSupportedException("Commands.Fire must support transactions.");
                    shot.Apply(transaction);
                });
                transaction.OnRollback(refundable.RefundRound);
            });
        }
    }
}
