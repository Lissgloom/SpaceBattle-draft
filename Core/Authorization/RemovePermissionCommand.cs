namespace SpaceBattle.Lib;

public sealed class RemovePermissionCommand : ICommand { private readonly IAuthorizable _target; public RemovePermissionCommand(IAuthorizable target) { ArgumentNullException.ThrowIfNull(target); _target = target; } public void Execute() => _target.Repository.RemovePermission(_target.SubjectId, _target.ObjectId, _target.Action); }
