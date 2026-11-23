namespace SpaceBattle.Lib;

public sealed class CreateCollisionInfoCommand : ICommand
{
    private readonly ICollisionInfoCreatable _context;
    public CreateCollisionInfoCommand(ICollisionInfoCreatable context)
    { ArgumentNullException.ThrowIfNull(context); _context = context; }

    public void Execute()
    {
        var first = _context.FirstPoints;
        var second = _context.SecondPoints;
        var candidates = _context.Candidates;
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(candidates);
        var firstPoints = first.ToArray(); var secondPoints = second.ToArray();
        var result = new List<CollisionState>();
        foreach (var state in candidates)
        {
            ArgumentNullException.ThrowIfNull(state);
            foreach (var point in firstPoints.Concat(secondPoints))
            {
                ArgumentNullException.ThrowIfNull(point);
                if (point.Dimension != state.Dimension) throw new ArgumentException("Point dimensions must match state.");
            }
            if (HasCollisionOnPath(firstPoints, secondPoints, state)) result.Add(state);
        }
        _context.RelativeStates = result;
    }

    // The discrete swept path uses Round(ToEven), matching the original 2D sampling.
    // Solve the possible tick interval per point pair instead of iterating billions of ticks.
    private static bool HasCollisionOnPath(Point[] first, Point[] second, CollisionState state)
    {
        long steps = 0;
        for (int axis = 0; axis < state.Dimension; axis++)
        {
            if (state.Velocity(axis) < int.MinValue || state.Velocity(axis) > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(state), "Generation velocity must fit int.");
            steps = Math.Max(steps, Math.Abs((long)state.Velocity(axis)));
        }
        foreach (var a in first)
        foreach (var b in second)
        {
            decimal lower = 0, upper = steps;
            bool possible = true;
            for (int axis = 0; axis < state.Dimension; axis++)
            {
                decimal target = (decimal)a[axis] - b[axis] - state.Position(axis);
                var velocity = state.Velocity(axis);
                if (velocity == 0)
                {
                    if (target != 0) { possible = false; break; }
                    continue;
                }
                decimal left = (target - 0.5m) * steps / velocity;
                decimal right = (target + 0.5m) * steps / velocity;
                lower = Math.Max(lower, Math.Min(left, right));
                upper = Math.Min(upper, Math.Max(left, right));
            }
            if (!possible || lower > upper) continue;
            long from = (long)Math.Ceiling(lower), to = (long)Math.Floor(upper);
            // At most boundary rounding may exclude the first candidate; the next is interior.
            for (long tick = from; tick <= to && tick <= from + 1; tick++)
            {
                bool matches = true;
                for (int axis = 0; axis < state.Dimension; axis++)
                {
                    decimal shift = steps == 0 ? 0 : Math.Round((decimal)state.Velocity(axis) * tick / steps, MidpointRounding.ToEven);
                    if ((decimal)b[axis] + state.Position(axis) + shift != a[axis]) { matches = false; break; }
                }
                if (matches) return true;
            }
        }
        return false;
    }
}
