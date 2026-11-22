namespace SpaceBattle.Lib;

public sealed record AgentActionMessage(string GameId, string AgentId, long Generation, string CommandKey, IReadOnlyDictionary<string, System.Text.Json.JsonElement> Arguments);
