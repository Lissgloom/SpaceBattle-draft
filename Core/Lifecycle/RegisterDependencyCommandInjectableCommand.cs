namespace SpaceBattle.Lib;

public class RegisterDependencyCommandInjectableCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    public RegisterDependencyCommandInjectableCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.CommandInjectable",
            (object[] _) => new CommandInjectableCommand()).Execute();
    }
}
