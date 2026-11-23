namespace SpaceBattle.Lib;

public interface IWeaponized
{
    /// <summary>Apply the validated initial state as one operation; failure must not publish partial state.</summary>
    void Initialize(Point position, Vector velocity, Angle direction);
}
