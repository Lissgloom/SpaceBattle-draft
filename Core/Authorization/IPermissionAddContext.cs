namespace SpaceBattle.Lib;
public interface IPermissionAddContext
{
    IPermissionAddRepository Repository { get; }
    string SubjectId { get; }
    string ObjectId { get; }
    string Action { get; }
}
