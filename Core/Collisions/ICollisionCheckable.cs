namespace SpaceBattle.Lib;

public interface ICollisionCheckable
{
    ICollisionObject Target { get; }
    IEnumerable<ICollisionObject> Others { get; }
    IReadOnlyDictionary<(string, string), CollisionTree> Storage { get; }
    void PublishResult(CollisionCheckResult result);
}
