namespace SpaceBattle.Lib;


public interface ICollisionInfoCreatable
{
    IEnumerable<Point> FirstPoints { get; }
    IEnumerable<Point> SecondPoints { get; }
    IEnumerable<int> RelativeXs { get; }
    IEnumerable<int> RelativeYs { get; }
    IEnumerable<int> RelativeVxs { get; }
    IEnumerable<int> RelativeVys { get; }
    IEnumerable<(int, int, int, int)> RelativeStates { set; }
}
