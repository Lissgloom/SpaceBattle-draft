namespace SpaceBattle.Lib;

internal static class MessagingGuard
{
    public static void EnsureState(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    public static void RejectPayload(bool invalid, string message)
    {
        if (invalid) throw new InvalidDataException(message);
    }
}
