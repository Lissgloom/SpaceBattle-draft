namespace SpaceBattle.Lib;

public class RegisterIoCDependencySendCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencySendCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.Send",
            (object[] args) =>
            {
                if (args.Length < 1 || args[0] is null)
                {
                    throw new ArgumentException("Expected non-null target object as first argument.");
                }

                var sendable = Ioc.Resolve<ISendable>("Adapters.ISendable", args);
                return new SendCommand(sendable);
            }).Execute();
    }
}
