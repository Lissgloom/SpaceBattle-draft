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
        foreach (var obj in others)
        {
            if (ReferenceEquals(target, obj))
            {
                continue;
            }

            if (storage.TryGetValue((target.Form, obj.Form), out var tree))
            {
                if (tree.Contains(GetRelativeState(target, obj)))
                {
                    collided.Add(obj);
                }
            }
        }

        _context.CollidedObjects = collided;
        _context.HasCollision = collided.Count > 0;
    }

    private static (int, int, int, int) GetRelativeState(ICollisionObject first, ICollisionObject second)
    {
        var deltaPos = second.Position - first.Position;
        var firstVel = first.Velocity;
        var secondVel = second.Velocity;

        if (deltaPos.Dimension < 2 || firstVel.Dimension < 2 || secondVel.Dimension < 2)
        {
            throw new ArgumentException("Position and velocity dimensions must be at least 2.");
        }

        return (deltaPos[0], deltaPos[1], secondVel[0] - firstVel[0], secondVel[1] - firstVel[1]);
    }
}
