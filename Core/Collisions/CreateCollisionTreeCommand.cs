namespace SpaceBattle.Lib;

public class CreateCollisionTreeCommand : ICommand
{
    private readonly ICollisionTreeCreatable _context;

    public CreateCollisionTreeCommand(ICollisionTreeCreatable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        _context.Tree = new CollisionTree(_context.RelativeStates);
    }
}
