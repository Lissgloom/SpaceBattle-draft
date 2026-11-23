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
        var repository = _context.Repository;
        var entity = _context.Entity;
        var id = _context.EntityId;
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(entity);
        if (string.IsNullOrWhiteSpace(id)) id = Guid.NewGuid().ToString();
        repository.Save(id, entity);
        _context.EntityId = id;
    }
}
