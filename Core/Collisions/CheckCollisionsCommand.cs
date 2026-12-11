namespace SpaceBattle.Lib;

public class CheckCollisionsCommand : ICommand
{
    private readonly ICollisionCheckable _context;

    public CheckCollisionsCommand(ICollisionCheckable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var target = _context.Target;
        var others = _context.Others;
        var storage = _context.Storage;

        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(storage);

        var collided = new List<ICollisionObject>();
        var seen = new HashSet<ICollisionObject>(ReferenceEqualityComparer.Instance) { target };
        foreach (var obj in others)
        {
            ArgumentNullException.ThrowIfNull(obj);
            if (!seen.Add(obj)) continue;

            var relativeState = GetRelativeState(target, obj);
            if (storage.TryGetValue((target.Form, obj.Form), out var tree))
            {
                if (tree.Contains(relativeState))
                {
                    collided.Add(obj);
                }
            }
        }

        _context.CollidedObjects = collided;
        _context.HasCollision = collided.Count > 0;
    }

    private static CollisionState GetRelativeState(ICollisionObject first, ICollisionObject second)
    {
        var firstPosition = first.Position;
        var secondPosition = second.Position;
        var firstVelocity = first.Velocity;
        var secondVelocity = second.Velocity;
        ArgumentNullException.ThrowIfNull(firstPosition);
        ArgumentNullException.ThrowIfNull(secondPosition);
        ArgumentNullException.ThrowIfNull(firstVelocity);
        ArgumentNullException.ThrowIfNull(secondVelocity);
        int n = firstPosition.Dimension;
        if (secondPosition.Dimension != n || firstVelocity.Dimension != n || secondVelocity.Dimension != n)
            throw new ArgumentException("Position and velocity dimensions must match.");
        return new CollisionState(
            Enumerable.Range(0, n).Select(i => (long)secondPosition[i] - firstPosition[i]),
            Enumerable.Range(0, n).Select(i => (long)secondVelocity[i] - firstVelocity[i]));
    }
}
