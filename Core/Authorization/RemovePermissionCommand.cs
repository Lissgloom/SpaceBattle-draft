namespace SpaceBattle.Lib;

public sealed class RemovePermissionCommand : ICommand { private readonly IPermissionRemoveContext _target; public RemovePermissionCommand(IPermissionRemoveContext target) { ArgumentNullException.ThrowIfNull(target); _target = target; } public void Execute() => _target.Repository.RemovePermission(_target.SubjectId, _target.ObjectId, _target.Action); }
