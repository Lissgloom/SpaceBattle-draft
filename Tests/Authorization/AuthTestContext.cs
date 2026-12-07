using SpaceBattle.Lib;
namespace SpaceBattle.Tests;
internal sealed record AuthTestContext(IAuthRepository Repository, string SubjectId, string ObjectId, string Action)
    : IPermissionCheckContext, IPermissionAddContext, IPermissionRemoveContext, IAuthenticatedPrincipal
{
    public IAuthenticatedPrincipal Principal => this;
    IPermissionCheckRepository IPermissionCheckContext.Repository => Repository;
    IPermissionAddRepository IPermissionAddContext.Repository => Repository;
    IPermissionRemoveRepository IPermissionRemoveContext.Repository => Repository;
}
