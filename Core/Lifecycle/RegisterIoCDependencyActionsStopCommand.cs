namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyActionsStopCommand : ICommand
{
    public void Execute() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
    {
        ["Actions.Stop"] = args => args is [{ } target] ? new StopCommand(IoC.Resolve<IStoppable>("Adapters.IStoppable", target))
            : throw new ArgumentException("Actions.Stop expects one non-null target.", nameof(args))
    }, rejectExisting: true).Execute();
}
