namespace SpaceBattle.Lib;

public interface IGenerationValidator { bool IsCurrent(string gameId, long generation); }
