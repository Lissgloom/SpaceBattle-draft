namespace SpaceBattle.Lib;

internal static class LoopGuard
{
    public static void RejectIf(bool invalid, string message)
    {
        if (invalid) throw new InvalidOperationException(message);
    }
}
