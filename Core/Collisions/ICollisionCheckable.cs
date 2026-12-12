namespace SpaceBattle.Lib;

public interface ICollisionCheckable
{
    ICollisionObject Target { get; }
    IEnumerable<ICollisionObject> Others { get; }
    IDictionary<(string, string), CollisionTree> Storage { get; }
    void PublishResult(CollisionCheckResult result);
}
