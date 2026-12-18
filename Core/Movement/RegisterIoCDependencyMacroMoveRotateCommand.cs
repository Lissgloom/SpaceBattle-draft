namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMacroMoveRotateCommand : ICommand
{
    public void Execute() => IoC.Resolve<ICommand>(
        "IoC.Register", "Macro.Move", new CreateMacroCommandStrategy("Specs.Move").Resolve).Execute();
}
