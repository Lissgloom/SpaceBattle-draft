namespace SpaceBattle.Lib;

public interface ICollisionObject
{
    string Form { get; }
    Point Position { get; }
    Vector Velocity { get; }
}
