namespace SpaceBattle.Lib;

public interface IShootable
{
    Point Position { get; }
    Vector Velocity { get; }
    Angle Direction { get; }
    IWeaponized Projectile { get; }
}
