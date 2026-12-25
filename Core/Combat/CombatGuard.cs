namespace SpaceBattle.Lib;

internal static class CombatGuard
{
    public static void RequireSteps(IReadOnlyList<ICommand> steps)
    {
        if (steps.Count == 0) throw new ArgumentException("Combat turn plan must not be empty.", nameof(steps));
    }

    public static void RequireFreshResult(GameOverResult result, GameOverResult? previous, IReadOnlyGameItem journal)
    {
        const string message = "Combat turn did not stage a fresh game-over result.";
        try
        {
            if (ReferenceEquals(result, previous) || !ReferenceEquals(result, journal.GetProperty(GameOverResult.PropertyName)))
                throw new InvalidOperationException(message);
        }
        catch (KeyNotFoundException error) { throw new InvalidOperationException(message, error); }
    }
}
