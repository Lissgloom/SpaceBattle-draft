namespace SpaceBattle.Lib;

public interface IGameLoop
{
    bool CanProceed();
    ICommand FetchNext();
    ICommand HandleError(ICommand? failedCommand, Exception exception);
}
