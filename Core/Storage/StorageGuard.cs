using System.Diagnostics.CodeAnalysis;

namespace SpaceBattle.Lib;

internal static class StorageGuard
{
    public static void RejectArgument(bool invalid, string message, string name)
    {
        if (invalid) throw new ArgumentException(message, name);
    }

    public static void RejectState([DoesNotReturnIf(true)] bool invalid, string message)
    {
        if (invalid) throw new InvalidOperationException(message);
    }

    public static void RejectFormat([DoesNotReturnIf(true)] bool invalid, string message)
    {
        if (invalid) throw new FormatException(message);
    }

    public static void RejectSchema([DoesNotReturnIf(true)] bool invalid, string message)
    {
        if (invalid) throw new InvalidDataException(message);
    }

    public static void RequireEntity(bool found, string id)
    {
        if (!found) throw new KeyNotFoundException(id);
    }
}
