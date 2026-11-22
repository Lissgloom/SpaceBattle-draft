namespace SpaceBattle.Lib;

public sealed record GameSessionBlueprint(
    string SessionId,
    IReadOnlyList<GameEntityBlueprint> Entities,
    IReadOnlyDictionary<string, string[]> MacroSpecs,
    int FrameLimit);
