namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMacroMoveRotateCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyMacroMoveRotateCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Move", (object[] args) => new CreateMacroCommandStrategy("Specs.Move", Ioc).Resolve(args)).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Rotate", (object[] args) => new CreateMacroCommandStrategy("Specs.Rotate", Ioc).Resolve(args)).Execute();
    }

}
