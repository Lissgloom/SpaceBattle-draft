namespace SpaceBattle.Lib;

public class RegisterDependencyCommandInjectableCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.CommandInjectable",
            (object[] _) => new CommandInjectableCommand()).Execute();
    }
}
