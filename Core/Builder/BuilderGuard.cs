namespace SpaceBattle.Lib;

internal static class BuilderGuard
{
    public static ISessionEntityStore RequireStore(ISessionEntityStore? store)
    {
        RejectState(store is null, "Initialize storage before populating entities.");
        return store!;
    }

    public static void RejectState(bool invalid, string message)
    {
        if (invalid) throw new InvalidOperationException(message);
    }

    public static void RejectArgument(bool invalid, string message, string? name = null)
    {
        if (invalid) throw new ArgumentException(message, name);
    }
}
