namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedInitializationCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        LoopStrategyRegistration.Publish(
            "Engine.Loop.CanProceed.Init",
            () =>
            {
                var container = IoC.Resolve<ICommandContainer>("Engine.Loop.Container");
                if (container.Size <= 0)
                {
                    return false;
                }

                var initialTick = IoC.Resolve<int>("Engine.Loop.CurrentTick.Get");
                IoC.Resolve<SpaceBattle.Lib.ICommand>("Engine.Loop.StartTick.Set", initialTick).Execute();

                LoopStrategyRegistration.Publish("Engine.Loop.CanProceed", () => IoC.Resolve<bool>("Engine.Loop.CanProceed.Runtime"));

                return true;
            });
    }
}
