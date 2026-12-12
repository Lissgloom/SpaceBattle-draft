namespace SpaceBattle.Lib;

internal sealed class SessionBuildTransaction(ITransactionContext transaction) : ITransactionContext
{
    private readonly List<Action> _publications = [];

    public void OnRollback(Action compensation) => transaction.OnRollback(compensation);

    public void Stage(Action publication) => _publications.Add(publication);

    public void Publish()
    {
        foreach (var publication in _publications) publication();
    }
}
