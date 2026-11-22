namespace SpaceBattle.Lib;

public class RegisterIoCDependencyRotateCommand : SpaceBattle.Lib.ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyRotateCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.Rotate",
            (object[] args) =>
            {
                if (args.Length < 1 || args[0] is null)
                {
                    throw new ArgumentException("Expected non-null target object as first argument.");
                }

                var rotating = Ioc.Resolve<IRotating>("Adapters.IRotating", args[0]);
                return new RotateCommand(rotating);
            }).Execute();
    }
}
