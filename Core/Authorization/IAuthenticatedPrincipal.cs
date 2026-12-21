namespace SpaceBattle.Lib;

public interface IAuthenticatedPrincipal
{
    string SubjectId { get; }
}