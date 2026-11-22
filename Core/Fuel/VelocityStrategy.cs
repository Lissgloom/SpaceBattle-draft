namespace SpaceBattle.Lib;

public sealed class VelocityStrategy
{
    public Vector Resolve(Angle angle, int speed) { ArgumentNullException.ThrowIfNull(angle); if (speed < 0) throw new ArgumentOutOfRangeException(nameof(speed)); var radians = 2 * Math.PI * angle.Numerator / angle.Denominator; return new Vector(checked((int)Math.Round(speed * Math.Cos(radians))), checked((int)Math.Round(speed * Math.Sin(radians)))); }
}
