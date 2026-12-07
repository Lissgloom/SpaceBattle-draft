namespace SpaceBattle.Lib;

public interface IGenerationValidator
{
    bool IsCurrent(string gameId, long generation);

    // Executes synchronously under the same boundary as advancement. Do not wait for workers here.
    bool RunIfCurrent(string gameId, long generation, Func<bool> action);
}
