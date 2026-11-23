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
        while (true)
        {
            ICommand? next = null;
            try
            {
                if (!_loop.CanProceed()) return;
                next = _loop.FetchNext();
                ArgumentNullException.ThrowIfNull(next);
                next.Execute();
            }
            catch (Exception ex)
            {
                var handler = _loop.HandleError(next, ex);
                ArgumentNullException.ThrowIfNull(handler);
                handler.Execute();
                // A failing predicate/fetch must not spin forever without consuming work.
                if (next is null) return;
            }
        }
    }
}
