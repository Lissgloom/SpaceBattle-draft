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
        var previous = _context.EntityId;
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(entity);
        var id = string.IsNullOrWhiteSpace(previous) ? Guid.NewGuid().ToString() : previous;
        repository.SaveAndPublish(id, entity, () => new TransactionalMacroCommand([new PublishId(_context, previous, id)]).Execute());
    }

    private sealed class PublishId(IGameEntityCreate context, string previous, string id) : ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction)
        {
            transaction.OnRollback(() => { if (context.EntityId != previous) context.EntityId = previous; });
            context.EntityId = id;
        }
    }
}
