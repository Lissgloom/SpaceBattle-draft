namespace SpaceBattle.Lib;

public class MoveCommand : ICommand
{
    private readonly IMoving _moving;

    public MoveCommand(IMoving moving)
    {
        ArgumentNullException.ThrowIfNull(moving);
        _moving = moving;
    }

    public void Execute()
    {
        _moving.Position = _moving.Position + _moving.Velocity;
    }
}
