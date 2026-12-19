namespace SpaceBattle.Lib;
public interface IPermissionCheckRepository { bool CheckPermission(string subjectId, string objectId, string action); }
