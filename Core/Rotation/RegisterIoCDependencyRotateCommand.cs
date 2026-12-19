namespace SpaceBattle.Lib;

public class RegisterIoCDependencyRotateCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Commands.Rotate",
            (object[] args) =>
            {
                if (args is not [object target])
                {
                    throw new ArgumentException("Expected exactly one non-null target.", nameof(args));
                }

                var rotating = IoC.Resolve<IRotating>("Adapters.IRotating", target);
                return new RotateCommand(rotating);
            }).Execute();
    }
}
