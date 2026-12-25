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
                var (item, observer) = ParseTurn(args, "Commands.Combat.Turn");
                return new CombatTurnCommand(new TurnContext(item,
                [
                    IoC.Resolve<ICommand>("Commands.ApplyDamage", item),
                    IoC.Resolve<ICommand>("Commands.DisableEntity", item)
                ], observer));
            }
        }).Execute();
    }

    private static ICommand CreateFatalImpact(object[] args)
    {
        var (item, observer) = ParseTurn(args, "Commands.Combat.FatalImpact");
        return new CombatTurnCommand(new TurnContext(item,
        [
            new DisableOnImpactCommand(IoC.Resolve<IFatalImpactTarget>("Adapters.IFatalImpactTarget", item))
        ], observer));
    }

    private static (TransactionalGameItem, IGameOverObserver?) ParseTurn(object[] args, string key) => args switch
    {
        [TransactionalGameItem item] => (item, null),
        [TransactionalGameItem item, IGameOverObserver observer] => (item, observer),
        _ => throw new ArgumentException($"{key} expects a transactional item and an optional game-over observer.", nameof(args))
    };

    private static object Target(object[] args, string key) => args is [{ } target]
        ? target : throw new ArgumentException($"{key} expects one non-null target.", nameof(args));

    private sealed class TurnContext(TransactionalGameItem item, IReadOnlyList<ICommand> steps, IGameOverObserver? observer) : ICombatTurnContext
    {
        public ICombatTurnSession Session { get; } = new CombatTurnSession(item,
            IoC.Resolve<IGameOverCheckCommand>("Commands.CheckGameOver", item));
        public IReadOnlyList<ICommand> Steps { get; } = steps;
        public IGameOverObserver? Observer { get; } = observer;
    }
}
