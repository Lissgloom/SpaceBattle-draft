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

        var principal = _context.Principal;
        ArgumentNullException.ThrowIfNull(principal);
        var subjectId = principal.SubjectId;
        var objectId = _context.ObjectId;
        var action = _context.Action;
        if (!repository.CheckPermission(subjectId, objectId, action))
        {
            throw new UnauthorizedAccessException(
                $"Access denied: Subject '{subjectId}' cannot perform '{action}' on '{objectId}'.");
        }
    }
}
