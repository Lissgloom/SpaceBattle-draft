using System.Diagnostics.CodeAnalysis;

namespace SpaceBattle.Lib;

internal static class AdapterGuard
{
    public static void RejectArgument([DoesNotReturnIf(true)] bool invalid, string message, string? name = null)
    {
        if (invalid) throw new ArgumentException(message, name);
    }

    public static void RejectState(bool invalid, string message)
    {
        if (invalid) throw new InvalidOperationException(message);
    }

    public static void RequireSupported(Type role)
    {
        if (!AdapterInterfaceContract.IsSupported(role))
            throw new NotSupportedException($"Interface '{role.FullName}' must expose only supported properties.");
    }
}
