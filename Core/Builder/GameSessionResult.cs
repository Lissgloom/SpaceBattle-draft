namespace SpaceBattle.Lib;

public sealed class GameSessionResult
{
    internal GameSessionResult(IGameSessionContext context)
    {
        SessionId = context.SessionId;
        Scope = context.Scope;
        Repository = context.Repository ?? throw new InvalidOperationException("The repository stage did not run.");
        CommandQueue = context.CommandQueue ?? throw new InvalidOperationException("The queue stage did not run.");
    }

    public string SessionId { get; }
    public Scope Scope { get; }
    public ISessionEntityStore Repository { get; }
    public ICommandContainer CommandQueue { get; }
}