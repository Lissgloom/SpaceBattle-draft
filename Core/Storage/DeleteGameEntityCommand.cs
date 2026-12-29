namespace SpaceBattle.Lib;

public class DeleteGameEntityCommand : ICommand
{
    private readonly IGameEntityDelete _context;

    public DeleteGameEntityCommand(IGameEntityDelete context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        _context.Repository.Remove(_context.EntityId);
    }
}
