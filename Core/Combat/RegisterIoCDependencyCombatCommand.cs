namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyCombatCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Commands.ApplyDamage", (object[] args) => args.Length == 1 && args[0] is not null ? new ApplyDamageCommand(IoC.Resolve<IDamageApplicable>("Adapters.IDamageApplicable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", (object[] args) => args.Length == 1 && args[0] is not null ? new DisableEntityCommand(IoC.Resolve<IEntityDisableContext>("Adapters.IEntityDisableContext", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckGameOver", (object[] args) => args.Length == 1 && args[0] is not null ? new CheckGameOverCommand(IoC.Resolve<IGameOverCheckable>("Adapters.IGameOverCheckable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.Combat.Turn", args =>
        {
            if (args is not [TransactionalGameItem item]) throw new ArgumentException("Expected a transactional item.", nameof(args));
            return new CombatTurnCommand(new TurnContext(item,
            [
                IoC.Resolve<ICommand>("Commands.ApplyDamage", item),
                IoC.Resolve<ICommand>("Commands.DisableEntity", item),
                IoC.Resolve<ICommand>("Commands.CheckGameOver", item)
            ]));
        }).Execute();
    }

    private sealed class TurnContext(TransactionalGameItem item, IReadOnlyList<ICommand> steps) : ICombatTurnContext
    {
        public TransactionalGameItem Item { get; } = item;
        public IReadOnlyList<ICommand> Steps { get; } = steps;
    }
}
