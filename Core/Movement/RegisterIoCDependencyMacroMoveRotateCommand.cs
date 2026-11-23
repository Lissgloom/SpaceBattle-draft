namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMacroMoveRotateCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Macro.Move", (object[] args) => new CreateMacroCommandStrategy("Specs.Move").Resolve(args)).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Macro.Rotate", (object[] args) => new CreateMacroCommandStrategy("Specs.Rotate").Resolve(args)).Execute();
    }

}
