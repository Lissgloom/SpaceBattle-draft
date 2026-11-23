namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedRuntimeCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Engine.Loop.CanProceed.Runtime",
            (object[] _) =>
            {
                var container = IoC.Resolve<ICommandContainer>("Engine.Loop.Container");
                var frameLimit = IoC.Resolve<int>("Engine.Loop.FrameLimit");
                var startTick = IoC.Resolve<int>("Engine.Loop.StartTick.Get");
                var currentTick = IoC.Resolve<int>("Engine.Loop.CurrentTick.Get");

                bool hasCapacity = ((long)currentTick - startTick) < frameLimit && container.Size > 0;

                if (!hasCapacity)
                {
                    IoC.Resolve<SpaceBattle.Lib.ICommand>(
                        "IoC.Register",
                        "Engine.Loop.CanProceed",
                        (object[] _) => (object)IoC.Resolve<bool>("Engine.Loop.CanProceed.Init")).Execute();
                }

                return (object)hasCapacity;
            }).Execute();
    }
}
