namespace SpaceBattle.Lib;

internal static class FuelGuard
{
    public static void CheckConsumption(int fuel, int consumption)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(fuel, "Fuel");
        ArgumentOutOfRangeException.ThrowIfNegative(consumption, "Consumption");
        EnsureState(fuel >= consumption, "Insufficient fuel.");
    }

    public static void CheckRefill(int fuel, int amount, int capacity)
    {
        if (fuel < 0 || capacity < fuel || amount < 0 || amount > capacity - fuel)
            throw new ArgumentOutOfRangeException("Amount");
    }

    public static void EnsureState(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    public static void EnsureArgument(bool valid, string message, string name)
    {
        if (!valid) throw new ArgumentException(message, name);
    }

    public static object Target(object[] args, string key)
    {
        EnsureArgument(args is [{ }], $"{key} expects one non-null target.", nameof(args));
        return args[0];
    }
}
