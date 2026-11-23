namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedStandardCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Engine.Loop.CanProceed",
            (object[] _) =>
            {
                var container = IoC.Resolve<ICommandContainer>("Engine.Loop.Container");
                return (object)(container.Size > 0);
            }).Execute();
    }
}
