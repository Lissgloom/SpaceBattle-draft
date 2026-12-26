namespace SpaceBattle.Lib;

public sealed class VelocityStrategy
{
    public Vector Resolve(Angle angle, int speed)
    {
        ArgumentNullException.ThrowIfNull(angle);
        ArgumentOutOfRangeException.ThrowIfNegative(speed);
        return new Vector(checked((int)Math.Round(speed * Math.Cos(angle))), checked((int)Math.Round(speed * Math.Sin(angle))));
    }
}
