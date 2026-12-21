namespace SpaceBattle.Lib;
public interface IPermissionCheckContext
{
    IPermissionCheckRepository Repository { get; }
    IAuthenticatedPrincipal Principal { get; }
    string ObjectId { get; }
    string Action { get; }
}
