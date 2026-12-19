namespace SpaceBattle.Lib;

public interface IWorkerMailbox : IWorkerStop
{
    ICommand? TakeUntilClosed();
}