namespace SpaceBattle.Lib;

public class CreateGameEntityCommand : ICommand
{
    private readonly IGameEntityCreate _context;

    public CreateGameEntityCommand(IGameEntityCreate context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        if (string.IsNullOrWhiteSpace(_context.EntityId))
        {
            _context.EntityId = Guid.NewGuid().ToString();
        }

        _context.Repository.Save(_context.EntityId, _context.Entity);
    }
}
