namespace SpaceBattle.Lib;

// Supplied by the host after authentication, never bound from a game action payload.
public interface IAuthenticatedPrincipal
{
    string SubjectId { get; }
}