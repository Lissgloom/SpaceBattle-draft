namespace SpaceBattle.Lib;

public interface IAuthorizable
{
    IAuthRepository Repository { get; }
    string SubjectId { get; }
    string ObjectId { get; }
    string Action { get; }
}
