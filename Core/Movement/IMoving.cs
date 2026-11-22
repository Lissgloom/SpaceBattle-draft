namespace SpaceBattle.Lib;

public interface IMoving
{
    Point Position { get; set; }
    Vector Velocity { get; }
}
