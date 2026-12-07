namespace SpaceBattle.Lib;

public sealed record AgentActionMessage(string GameId, string AgentId, long Generation, string CommandKey, IReadOnlyDictionary<string, System.Text.Json.JsonElement> Arguments)
{
    internal AgentActionMessage Snapshot()
    {
        var arguments = Arguments.ToDictionary(pair => pair.Key, pair => pair.Value.Clone(), StringComparer.Ordinal);
        return this with { Arguments = new System.Collections.ObjectModel.ReadOnlyDictionary<string, System.Text.Json.JsonElement>(arguments) };
    }
}
