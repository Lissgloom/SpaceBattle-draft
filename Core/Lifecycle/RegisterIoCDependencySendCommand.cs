namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencySendCommand : ICommand
{
    public void Execute() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
    {
        ["Commands.Send"] = args => args is [{ } target] ? new SendCommand(IoC.Resolve<ISendable>("Adapters.ISendable", target))
            : throw new ArgumentException("Commands.Send expects one non-null target.", nameof(args))
    }, rejectExisting: true).Execute();
}
