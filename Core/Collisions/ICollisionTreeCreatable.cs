namespace SpaceBattle.Lib;

public interface ICollisionTreeCreatable { IEnumerable<(int, int, int, int)> RelativeStates { get; } CollisionTree Tree { set; } }
