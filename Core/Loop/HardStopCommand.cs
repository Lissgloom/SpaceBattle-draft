namespace SpaceBattle.Lib;

public sealed class HardStopCommand : ICommand
{
    private readonly IWorkerStop _worker;
    public HardStopCommand(IWorkerStop worker) => _worker = worker ?? throw new ArgumentNullException(nameof(worker));
    public void Execute() => _worker.HardStop();
}