namespace SpaceBattle.Lib;

public interface IReadOnlyGameItem
{
    object GetProperty(string name);
}