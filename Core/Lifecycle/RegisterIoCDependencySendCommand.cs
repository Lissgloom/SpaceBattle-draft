namespace SpaceBattle.Lib;

public class RegisterIoCDependencySendCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.Send",
            (object[] args) =>
            {
                if (args.Length < 1 || args[0] is null)
                {
                    throw new ArgumentException("Expected non-null target object as first argument.");
                }

                var sendable = IoC.Resolve<ISendable>("Adapters.ISendable", args);
                return new SendCommand(sendable);
            }).Execute();
    }
}
