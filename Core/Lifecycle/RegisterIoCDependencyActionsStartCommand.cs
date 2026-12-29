namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyActionsStartCommand : ICommand
{
    public void Execute() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
    {
        ["Actions.Start"] = args => args is [{ } target] ? new StartCommand(IoC.Resolve<IStartable>("Adapters.IStartable", target))
            : throw new ArgumentException("Actions.Start expects one non-null target.", nameof(args))
    }, rejectExisting: true).Execute();
}
