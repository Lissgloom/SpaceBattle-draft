namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyCombatCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Commands.ApplyDamage", (object[] args) => args.Length == 1 && args[0] is not null ? new ApplyDamageCommand(IoC.Resolve<IDamageApplicable>("Adapters.IDamageApplicable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", (object[] args) => args.Length == 1 && args[0] is not null ? new DisableEntityCommand(IoC.Resolve<IEntityDisableContext>("Adapters.IEntityDisableContext", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckGameOver", (object[] args) => args.Length == 1 && args[0] is not null ? new CheckGameOverCommand(IoC.Resolve<IGameOverCheckable>("Adapters.IGameOverCheckable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
    }

}
