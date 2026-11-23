namespace SpaceBattle.Lib;

public sealed class Angle : IEquatable<Angle>
{
    public const int DefaultDenominator = 8;

    public int Numerator { get; }
    public int Denominator { get; }

    public Angle(int numerator, int denominator = DefaultDenominator)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);

        Denominator = denominator;
        Numerator = (int)(((long)numerator % denominator + denominator) % denominator);
    }

    public static Angle operator +(Angle a, Angle b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.Denominator != b.Denominator)
        {
            throw new ArgumentException(
                $"Cannot add angles with different denominators ({a.Denominator} and {b.Denominator}).");
        }

        return new Angle((int)(((long)a.Numerator + b.Numerator) % a.Denominator), a.Denominator);
    }

    public static implicit operator double(Angle a)
    {
        ArgumentNullException.ThrowIfNull(a);
        return 2 * Math.PI * a.Numerator / a.Denominator;
    }

    public bool Equals(Angle? other)
    {
        return other is not null
            && Numerator == other.Numerator
            && Denominator == other.Denominator;
    }

    public override bool Equals(object? obj)
    {
        return obj is Angle other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Numerator, Denominator);
    }

    public static bool operator ==(Angle? a, Angle? b)
    {
        return Equals(a, b);
    }

    public static bool operator !=(Angle? a, Angle? b)
    {
        return !Equals(a, b);
    }
}
