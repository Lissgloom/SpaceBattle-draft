namespace SpaceBattle.Lib;

public interface ICollisionStorageEntry
{
    string FirstForm { get; }
    string SecondForm { get; }
    CollisionTree Tree { get; }
    IDictionary<(string, string), CollisionTree> Storage { get; }
}
