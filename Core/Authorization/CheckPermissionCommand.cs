namespace SpaceBattle.Lib;

public class CheckPermissionCommand : ICommand
{
    private readonly IPermissionCheckContext _context;

    public CheckPermissionCommand(IPermissionCheckContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var repository = _context.Repository;
        ArgumentNullException.ThrowIfNull(repository);

        if (!repository.CheckPermission(_context.SubjectId, _context.ObjectId, _context.Action))
        {
            throw new UnauthorizedAccessException(
                $"Access denied: Subject '{_context.SubjectId}' cannot perform '{_context.Action}' on '{_context.ObjectId}'.");
        }
    }
}
