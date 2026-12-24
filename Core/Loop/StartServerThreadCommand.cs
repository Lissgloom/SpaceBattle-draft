namespace SpaceBattle.Lib;

public sealed class StartServerThreadCommand : ICommand
{
    private readonly IWorkerStart _worker;
    public StartServerThreadCommand(IWorkerStart worker) => _worker = worker ?? throw new ArgumentNullException(nameof(worker));
    public void Execute() => _worker.Start();
}