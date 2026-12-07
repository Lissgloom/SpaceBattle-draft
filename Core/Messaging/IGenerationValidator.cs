namespace SpaceBattle.Lib;

public interface IGenerationValidator
{
    bool IsCurrent(string gameId, long generation);

    bool RunIfCurrent(string gameId, long generation, Func<bool> action);
}
