namespace SpaceBattle.Lib;

public sealed record GameStateSnapshot(string GameId, long Generation, IReadOnlyDictionary<string, IReadOnlyDictionary<string, System.Text.Json.JsonElement>> Entities);
