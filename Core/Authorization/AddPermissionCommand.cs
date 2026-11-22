namespace SpaceBattle.Lib;

public class AddPermissionCommand : ICommand
{
    private readonly IAuthorizable _context;

    public AddPermissionCommand(IAuthorizable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var repository = _context.Repository;
        ArgumentNullException.ThrowIfNull(repository);

        repository.AddPermission(_context.SubjectId, _context.ObjectId, _context.Action);
    }
}
