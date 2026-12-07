namespace SpaceBattle.Lib;

public interface ICollisionIndexBuildable
{
    IEnumerable<CollisionState> RelativeStates { get; }
    CollisionTree Index { set; }
}