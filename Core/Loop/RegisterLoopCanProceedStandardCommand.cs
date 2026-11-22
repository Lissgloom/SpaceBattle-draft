namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedStandardCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    public RegisterLoopCanProceedStandardCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Engine.Loop.CanProceed",
            (object[] _) =>
            {
                var container = Ioc.Resolve<ICommandContainer>("Engine.Loop.Container");
                return (object)(container.Size > 0);
            }).Execute();
    }
}
