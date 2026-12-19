namespace SpaceBattle.Lib;

public interface IAdapterFactory<out T> where T : class
{
    T Create(IReadOnlyGameItem item);
}
