namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedRuntimeCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    public RegisterLoopCanProceedRuntimeCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Engine.Loop.CanProceed.Runtime",
            (object[] _) =>
            {
                var container = Ioc.Resolve<ICommandContainer>("Engine.Loop.Container");
                var frameLimit = Ioc.Resolve<int>("Engine.Loop.FrameLimit");
                var startTick = Ioc.Resolve<int>("Engine.Loop.StartTick.Get");
                var currentTick = Ioc.Resolve<int>("Engine.Loop.CurrentTick.Get");

                bool hasCapacity = (currentTick - startTick) < frameLimit && container.Size > 0;

                if (!hasCapacity)
                {
                    Ioc.Resolve<SpaceBattle.Lib.ICommand>(
                        "IoC.Register",
                        "Engine.Loop.CanProceed",
                        (object[] _) => (object)Ioc.Resolve<bool>("Engine.Loop.CanProceed.Init")).Execute();
                }

                return (object)hasCapacity;
            }).Execute();
    }
}
