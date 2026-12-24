namespace SpaceBattle.Lib;
public interface ICollisionInfoCreatable
{
    IEnumerable<Point> FirstPoints { get; }
    IEnumerable<Point> SecondPoints { get; }
    IEnumerable<CollisionState> Candidates { get; }
    IReadOnlyCollection<CollisionState> RelativeStates { set; }
}
