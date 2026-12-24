namespace SpaceBattle.Lib;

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
    public IReadOnlyDictionary<(string, string), CollisionTree> Storage => _context.Storage;
    public void PublishResult(CollisionCheckResult result) => _context.PublishResult(result);
}

public static class CollisionsBroadphaseRegistration
{
    public static ICommand Create() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
    {
        ["Collisions.SpatialGrid.Create"] = args =>
        {
            CollisionGuard.RejectArgument(args.Length is not (2 or 3),
                "Expected dimension, cell size and optionally search distance.", nameof(args));
            foreach (var arg in args) ArgumentNullException.ThrowIfNull(arg);
            return args.Length == 3
                ? new SpatialGridIndex((int)args[0], (int)args[1], (int)args[2])
                : new SpatialGridIndex((int)args[0], (int)args[1]);
        },
        ["Collisions.Broadphase.Check"] = args =>
        {
            CollisionGuard.RejectArgument(args.Length != 2,
                "Expected a check context and candidate provider.", nameof(args));
            foreach (var arg in args) ArgumentNullException.ThrowIfNull(arg);
            return new CheckCollisionsCommand(new SpatialCollisionCheckContext((ICollisionCheckable)args[0], (ICollisionCandidateProvider)args[1]));
        }
    });
}