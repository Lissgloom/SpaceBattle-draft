namespace SpaceBattle.Lib;

internal static class CollisionGuard
{
    public static void RejectArgument(bool invalid, string message, string? name = null)
    {
        if (invalid) throw new ArgumentException(message, name);
    }

    public static void ValidateGrid(int dimension, int cellSize, int searchDistance)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dimension);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSize);
        ArgumentOutOfRangeException.ThrowIfNegative(searchDistance);
    }

    public static void RequireCellBudget(long cells, long limit, string name)
    {
        if (cells > limit)
            throw new ArgumentOutOfRangeException(name, "The neighborhood exceeds the cell budget.");
    }
}
