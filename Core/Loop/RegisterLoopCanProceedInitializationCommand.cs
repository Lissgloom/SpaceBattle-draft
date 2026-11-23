namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedInitializationCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Engine.Loop.CanProceed.Init",
            (object[] _) =>
            {
                var container = IoC.Resolve<ICommandContainer>("Engine.Loop.Container");
                if (container.Size <= 0)
                {
                    return (object)false;
                }

                var initialTick = IoC.Resolve<int>("Engine.Loop.CurrentTick.Get");
                IoC.Resolve<SpaceBattle.Lib.ICommand>("Engine.Loop.StartTick.Set", initialTick).Execute();

                IoC.Resolve<SpaceBattle.Lib.ICommand>(
                    "IoC.Register",
                    "Engine.Loop.CanProceed",
                    (object[] _) => (object)IoC.Resolve<bool>("Engine.Loop.CanProceed.Runtime")).Execute();

                return (object)true;
            }).Execute();
    }
}
