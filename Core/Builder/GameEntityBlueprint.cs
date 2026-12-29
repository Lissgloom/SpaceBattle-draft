namespace SpaceBattle.Lib;

public sealed record GameEntityBlueprint(
    string EntityId,
    IReadOnlyDictionary<string, object> Properties);
