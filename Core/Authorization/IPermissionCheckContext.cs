namespace SpaceBattle.Lib;
public interface IPermissionCheckContext
{
    IPermissionCheckRepository Repository { get; }
    string SubjectId { get; }
    string ObjectId { get; }
    string Action { get; }
}
