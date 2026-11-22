namespace SpaceBattle.Lib;

public interface IGameOverCheckable { IEnumerable<string> ActiveTeams { get; } bool IsGameOver { set; } string? Winner { set; } }
