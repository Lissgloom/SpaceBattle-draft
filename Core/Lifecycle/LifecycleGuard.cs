namespace SpaceBattle.Lib;

internal static class LifecycleGuard
{
    public static void RequireSameProxy(ICommandInjectable injectable, ICommand queued, string message)
    {
        if (!ReferenceEquals(injectable, queued)) throw new ArgumentException(message);
    }

    public static void RejectState(bool invalid, string message)
    {
        if (invalid) throw new InvalidOperationException(message);
    }
}
