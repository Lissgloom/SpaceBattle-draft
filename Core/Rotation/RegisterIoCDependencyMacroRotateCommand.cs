namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMacroRotateCommand : ICommand
{
    public void Execute() => IoC.Resolve<ICommand>(
        "IoC.Register", "Macro.Rotate", new CreateMacroCommandStrategy("Specs.Rotate").Resolve).Execute();
}
