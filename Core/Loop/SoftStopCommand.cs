namespace SpaceBattle.Lib;

public sealed class SoftStopCommand : ICommand
{
    private readonly IWorkerStop _worker;
    public SoftStopCommand(IWorkerStop worker) => _worker = worker ?? throw new ArgumentNullException(nameof(worker));
    public void Execute() => _worker.SoftStop();
}