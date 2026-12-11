namespace SpaceBattle.Lib;

public interface IAtomicGameItem : IGameItem
{
    void Publish(IReadOnlyDictionary<string, object> changes);
}