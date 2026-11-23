namespace SpaceBattle.Lib;
public interface IPermissionRemoveContext
{
    IPermissionRemoveRepository Repository { get; }
    string SubjectId { get; }
    string ObjectId { get; }
    string Action { get; }
}
