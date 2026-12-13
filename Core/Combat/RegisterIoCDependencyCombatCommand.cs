namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyCombatCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Commands.ApplyDamage"] = args => new ApplyDamageCommand(IoC.Resolve<IDamageApplicable>("Adapters.IDamageApplicable", Target(args, "Commands.ApplyDamage"))),
            ["Commands.DisableEntity"] = args => new DisableEntityCommand(IoC.Resolve<IEntityDisableContext>("Adapters.IEntityDisableContext", Target(args, "Commands.DisableEntity"))),
            ["Commands.CheckGameOver"] = args => new CheckGameOverCommand(IoC.Resolve<IGameOverCheckable>("Adapters.IGameOverCheckable", Target(args, "Commands.CheckGameOver"))),
            ["Commands.Combat.FatalImpact"] = CreateFatalImpact,
            ["Commands.Combat.Turn"] = args =>
            {
                var observer = args switch
                {
                    [TransactionalGameItem] => null,
                    [TransactionalGameItem, IGameOverObserver receiver] => receiver,
                    _ => throw new ArgumentException("Commands.Combat.Turn expects a transactional item and an optional game-over observer.", nameof(args))
                };
                var item = (TransactionalGameItem)args[0];
                return new CombatTurnCommand(new TurnContext(item,
                [
                    IoC.Resolve<ICommand>("Commands.ApplyDamage", item),
                    IoC.Resolve<ICommand>("Commands.DisableEntity", item),
                    IoC.Resolve<ICommand>("Commands.CheckGameOver", item)
                ], observer));
            }
        }).Execute();
    }

    private static ICommand CreateFatalImpact(object[] args)
    {
        var observer = args switch
        {
            [TransactionalGameItem] => null,
            [TransactionalGameItem, IGameOverObserver receiver] => receiver,
            _ => throw new ArgumentException("Fatal impact expects a transactional item and an optional observer.", nameof(args))
        };
        var item = (TransactionalGameItem)args[0];
        return new CombatTurnCommand(new TurnContext(item,
        [
            new DisableOnImpactCommand(IoC.Resolve<IFatalImpactTarget>("Adapters.IFatalImpactTarget", item)),
            IoC.Resolve<ICommand>("Commands.CheckGameOver", item)
        ], observer));
    }

    private static object Target(object[] args, string key) => args is [{ } target]
        ? target : throw new ArgumentException($"{key} expects one non-null target.", nameof(args));

    private sealed class TurnContext(TransactionalGameItem item, IReadOnlyList<ICommand> steps, IGameOverObserver? observer) : ICombatTurnContext
    {
        public TransactionalGameItem Item { get; } = item;
        public IReadOnlyList<ICommand> Steps { get; } = steps;
        public IGameOverObserver? Observer { get; } = observer;
    }
}
