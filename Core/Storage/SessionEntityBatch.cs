namespace SpaceBattle.Lib;

internal static class SessionEntityBatch
{
    internal static IReadOnlyCollection<KeyValuePair<string, IGameItem>> Validate(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        var batch = new Dictionary<string, IGameItem>(StringComparer.Ordinal);
        foreach (var (id, item) in entities)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);
            ArgumentNullException.ThrowIfNull(item);
            batch.Add(id, item);
        }
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string, IGameItem>(batch);
    }
}