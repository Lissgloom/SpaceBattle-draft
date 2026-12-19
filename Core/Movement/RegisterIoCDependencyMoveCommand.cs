namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMoveCommand : ICommand
{
    public void Execute() => IoC.Resolve<ICommand>("IoC.Register", "Commands.Move", Create).Execute();

    private static ICommand Create(object[] args)
    {
        if (args is not [object target]) throw new ArgumentException("Expected target.");
        var moving = target as IMoving ?? IoC.Resolve<IMoving>("Adapters.IMoving", target);
        return new MoveCommand(moving);
    }
}
