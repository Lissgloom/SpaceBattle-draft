namespace SpaceBattle.Lib;

public interface IWeaponized
{
    Point Position { set; }
    Vector Velocity { set; }
    Angle Direction { set; }
}
