namespace SpaceBattle.Lib;

public sealed class ServerThread : IWorkerStart
{
    private readonly Thread _thread;
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ServerThread(IGameLoop loop, Scope scope)
    {
        ArgumentNullException.ThrowIfNull(loop);
        var scopedLoop = new InSeparateScopeCommand(new GameLoopCommand(new ScopedGameLoop(loop, scope)), scope);
        _thread = new Thread(() => Run(scopedLoop)) { IsBackground = true };
    }

    public Task Completion => _completion.Task;
    public void Start() => _thread.Start();

    private void Run(ICommand loop)
    {
        try
        {
            loop.Execute();
            _completion.SetResult();
        }
        catch (Exception exception)
        {
            _completion.SetException(exception);
        }
    }
}