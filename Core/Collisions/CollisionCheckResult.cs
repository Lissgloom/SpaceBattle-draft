namespace SpaceBattle.Lib;

public sealed class CollisionCheckResult(IEnumerable<ICollisionObject> collidedObjects)
{
    public IReadOnlyList<ICollisionObject> CollidedObjects { get; } = Array.AsReadOnly(collidedObjects.ToArray());
    public bool HasCollision => CollidedObjects.Count != 0;
}
