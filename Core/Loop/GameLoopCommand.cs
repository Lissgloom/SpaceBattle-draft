namespace SpaceBattle.Lib;

public class GameLoopCommand : ICommand
{
    private readonly IGameLoop _loop;

    public GameLoopCommand(IGameLoop loop)
    {
        ArgumentNullException.ThrowIfNull(loop);
        _loop = loop;
    }

    public void Execute()
    {
        while (_loop.CanProceed())
        {
            var nextCmd = _loop.FetchNext();
            ArgumentNullException.ThrowIfNull(nextCmd);

            try
            {
                nextCmd.Execute();
            }
            catch (Exception ex)
            {
                var errorHandler = _loop.HandleError(nextCmd, ex);
                ArgumentNullException.ThrowIfNull(errorHandler);
                errorHandler.Execute();
            }
        }
    }
}
