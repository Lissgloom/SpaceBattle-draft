namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedRuntimeCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        LoopStrategyRegistration.Publish(
            "Engine.Loop.CanProceed.Runtime",
            () =>
            {
                var container = IoC.Resolve<ICommandContainer>("Engine.Loop.Container");
                var frameLimit = IoC.Resolve<int>("Engine.Loop.FrameLimit");
                var startTick = IoC.Resolve<int>("Engine.Loop.StartTick.Get");
                var currentTick = IoC.Resolve<int>("Engine.Loop.CurrentTick.Get");

                bool hasCapacity = ((long)currentTick - startTick) < frameLimit && container.Size > 0;

                if (!hasCapacity)
                {
                    LoopStrategyRegistration.Publish("Engine.Loop.CanProceed", () => IoC.Resolve<bool>("Engine.Loop.CanProceed.Init"));
                }

                return hasCapacity;
            });
    }
}
