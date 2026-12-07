namespace SpaceBattle.Lib;

public interface IWorkerMailbox : IWorkerStop
{
    // Blocks until a command can be claimed or the stopped mailbox has no work left.
    ICommand? TakeUntilClosed();
}