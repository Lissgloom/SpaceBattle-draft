namespace SpaceBattle.Lib;

public sealed class RegisterDependencyCommandInjectableCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Commands.CommandInjectable"] = args => args is [] ? new CommandInjectableCommand()
                : throw new ArgumentException("Commands.CommandInjectable expects no arguments.", nameof(args))
        }, rejectExisting: true).Execute();
    }
}
