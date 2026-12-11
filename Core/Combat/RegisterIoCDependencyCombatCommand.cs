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
            ["Commands.Combat.Turn"] = args =>
            {
                if (args is not [TransactionalGameItem item]) throw new ArgumentException("Commands.Combat.Turn expects one transactional item.", nameof(args));
                return new CombatTurnCommand(new TurnContext(item,
                [
                    IoC.Resolve<ICommand>("Commands.ApplyDamage", item),
                    IoC.Resolve<ICommand>("Commands.DisableEntity", item),
                    IoC.Resolve<ICommand>("Commands.CheckGameOver", item)
                ]));
            }
        }).Execute();
    }

    private static object Target(object[] args, string key) => args is [{ } target]
        ? target : throw new ArgumentException($"{key} expects one non-null target.", nameof(args));

    private sealed class TurnContext(TransactionalGameItem item, IReadOnlyList<ICommand> steps) : ICombatTurnContext
    {
        public TransactionalGameItem Item { get; } = item;
        public IReadOnlyList<ICommand> Steps { get; } = steps;
    }
}
