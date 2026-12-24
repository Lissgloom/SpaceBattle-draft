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
                CollisionGuard.RejectArgument(point.Dimension != state.Dimension,
                    "Point dimensions must match state.");
            }
            if (HasCollisionOnPath(firstPoints, secondPoints, state)) result.Add(state);
        }
        _context.RelativeStates = result;
    }

    private static bool HasCollisionOnPath(Point[] first, Point[] second, CollisionState state)
    {
        foreach (var a in first)
        foreach (var b in second)
            if (MeetWithinTick(a, b, state)) return true;
        return false;
    }

    private static bool MeetWithinTick(Point first, Point second, CollisionState state)
    {
        Int128 numerator = 0, denominator = 0;
        for (var axis = 0; axis < state.Dimension; axis++)
        {
            var displacement = (Int128)first[axis] - second[axis] - state.Position(axis);
            Int128 velocity = state.Velocity(axis);
            if (velocity == 0)
            {
                if (displacement != 0) return false;
                continue;
            }
            if (velocity < 0) (displacement, velocity) = (-displacement, -velocity);
            if (displacement < 0 || displacement > velocity) return false;
            if (denominator == 0)
            {
                (numerator, denominator) = (displacement, velocity);
            }
            else if (displacement * denominator != numerator * velocity) return false;
        }
        return true;
    }
}
