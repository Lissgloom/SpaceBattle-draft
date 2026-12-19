namespace SpaceBattle.Lib;
public interface IGameItem : IReadOnlyGameItem
{
    void SetProperty(string name, object value);
}
