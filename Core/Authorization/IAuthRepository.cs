namespace SpaceBattle.Lib;

public interface IAuthRepository
{
    bool CheckPermission(string subjectId, string objectId, string action);
    void AddPermission(string subjectId, string objectId, string action);
    void RemovePermission(string subjectId, string objectId, string action);
}
