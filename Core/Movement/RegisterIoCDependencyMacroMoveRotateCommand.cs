namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMacroMoveRotateCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Macro.Move"] = new CreateMacroCommandStrategy("Specs.Move").Resolve,
            ["Macro.Rotate"] = new CreateMacroCommandStrategy("Specs.Rotate").Resolve
        }).Execute();
    }

}
