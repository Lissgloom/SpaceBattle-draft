namespace SpaceBattle.Lib;

internal static class CombatGuard
{
    public static void RequireSteps(IReadOnlyList<ICommand> steps)
    {
        if (steps.Count == 0) throw new ArgumentException("Combat turn plan must not be empty.", nameof(steps));
    }

    public static void RequireFreshResult(GameOverResult result, GameOverResult? previous, IReadOnlyGameItem journal)
    {
        if (ReferenceEquals(result, previous) || !ReferenceEquals(result, journal.GetProperty(GameOverResult.PropertyName)))
            throw new InvalidOperationException("The turn must stage its own game-over result.");
    }
}
