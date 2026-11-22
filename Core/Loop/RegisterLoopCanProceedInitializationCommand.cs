namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedInitializationCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    public RegisterLoopCanProceedInitializationCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Engine.Loop.CanProceed.Init",
            (object[] _) =>
            {
                var container = Ioc.Resolve<ICommandContainer>("Engine.Loop.Container");
                if (container.Size <= 0)
                {
                    return (object)false;
                }

                var initialTick = Ioc.Resolve<int>("Engine.Loop.CurrentTick.Get");
                Ioc.Resolve<SpaceBattle.Lib.ICommand>("Engine.Loop.StartTick.Set", initialTick).Execute();

                Ioc.Resolve<SpaceBattle.Lib.ICommand>(
                    "IoC.Register",
                    "Engine.Loop.CanProceed",
                    (object[] _) => (object)Ioc.Resolve<bool>("Engine.Loop.CanProceed.Runtime")).Execute();

                return (object)true;
            }).Execute();
    }
}
