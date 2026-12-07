namespace SpaceBattle.Lib;

// Replaces only candidate selection; keeps the existing narrowphase contract and outputs.
public sealed class SpatialCollisionCheckContext : ICollisionCheckable
{
    private readonly ICollisionCheckable _context;
    private readonly ICollisionCandidateProvider _candidates;

    public SpatialCollisionCheckContext(ICollisionCheckable context, ICollisionCandidateProvider candidates)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(candidates);
        _context = context;
        _candidates = candidates;
    }

    public ICollisionObject Target => _context.Target;
    public IEnumerable<ICollisionObject> Others => _candidates.GetCandidates(Target);
    public IDictionary<(string, string), CollisionTree> Storage => _context.Storage;
    public bool HasCollision { set => _context.HasCollision = value; }
    public IReadOnlyCollection<ICollisionObject> CollidedObjects { set => _context.CollidedObjects = value; }
}

public static class CollisionsBroadphaseRegistration
{
    public static ICommand Create() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
    {
        ["Collisions.SpatialGrid.Create"] = args => args.Length == 3
            ? new SpatialGridIndex((int)args[0], (int)args[1], (int)args[2])
            : new SpatialGridIndex((int)args[0], (int)args[1]),
        ["Collisions.Broadphase.Check"] = args => new CheckCollisionsCommand(
            new SpatialCollisionCheckContext((ICollisionCheckable)args[0], (ICollisionCandidateProvider)args[1]))
    });
}