namespace SpaceBattle.Lib.Negotiation;

internal static class NegotiationGuard
{
    public static void RejectState(bool invalid, string message)
    {
        if (invalid) throw new InvalidOperationException(message);
    }

    public static void RejectArgument(bool invalid, string message, string? name = null)
    {
        if (invalid) throw new ArgumentException(message, name);
    }
}
