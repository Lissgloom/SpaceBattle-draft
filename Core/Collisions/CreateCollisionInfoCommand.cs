namespace SpaceBattle.Lib;

public class CreateCollisionInfoCommand : ICommand
{
    private readonly ICollisionInfoCreatable _context;

    public CreateCollisionInfoCommand(ICollisionInfoCreatable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var firstPoints = ToPointsSet(_context.FirstPoints);
        var secondPoints = ToPointsSet(_context.SecondPoints);

        var states = new List<(int, int, int, int)>();
        foreach (var x in _context.RelativeXs)
        {
            foreach (var y in _context.RelativeYs)
            {
                foreach (var vx in _context.RelativeVxs)
                {
                    foreach (var vy in _context.RelativeVys)
                    {
                        if (HasCollisionOnPath(firstPoints, secondPoints, x, y, vx, vy))
                        {
                            states.Add((x, y, vx, vy));
                        }
                    }
                }
            }
        }

        _context.RelativeStates = states;
    }

    private static bool HasCollisionOnPath(
        HashSet<(int X, int Y)> firstPoints,
        HashSet<(int X, int Y)> secondPoints,
        int x,
        int y,
        int vx,
        int vy)
    {
        int steps = Math.Max(Math.Abs(vx), Math.Abs(vy));
        if (steps == 0)
        {
            return secondPoints.Any(p => firstPoints.Contains((p.X + x, p.Y + y)));
        }

        for (int i = 0; i <= steps; i++)
        {
            int cx = x + (int)Math.Round((double)vx * i / steps);
            int cy = y + (int)Math.Round((double)vy * i / steps);
            if (secondPoints.Any(p => firstPoints.Contains((p.X + cx, p.Y + cy))))
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<(int X, int Y)> ToPointsSet(IEnumerable<Point> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        var result = new HashSet<(int X, int Y)>();
        foreach (var p in points)
        {
            ArgumentNullException.ThrowIfNull(p);
            if (p.Dimension < 2)
            {
                throw new ArgumentException("Object points must be at least two-dimensional.");
            }

            result.Add((p[0], p[1]));
        }

        return result;
    }
}
