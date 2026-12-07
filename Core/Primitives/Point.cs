namespace SpaceBattle.Lib;

public sealed class Point : IEquatable<Point>
{
    private readonly int[] _coordinates;

    public Point(params int[] coordinates)
    {
        ArgumentNullException.ThrowIfNull(coordinates);

        if (coordinates.Length == 0)
        {
            throw new ArgumentException("Point must have at least one coordinate.", nameof(coordinates));
        }

        _coordinates = (int[])coordinates.Clone();
    }

    public int Dimension => _coordinates.Length;

    public int this[int index] => _coordinates[index];

    public static Point operator +(Point point, Vector vector)
    {
        ArgumentNullException.ThrowIfNull(point);
        ArgumentNullException.ThrowIfNull(vector);

        if (point.Dimension != vector.Dimension)
        {
            throw new ArgumentException(
                $"Cannot add point of dimension {point.Dimension} and vector of dimension {vector.Dimension}.");
        }

        var result = new int[point.Dimension];
        for (int i = 0; i < point.Dimension; i++)
        {
            result[i] = checked(point._coordinates[i] + vector[i]);
        }

        return new Point(result);
    }

    public static Vector operator -(Point p1, Point p2)
    {
        ArgumentNullException.ThrowIfNull(p1);
        ArgumentNullException.ThrowIfNull(p2);

        if (p1.Dimension != p2.Dimension)
        {
            throw new ArgumentException(
                $"Cannot subtract points of different dimensions ({p1.Dimension} and {p2.Dimension}).");
        }

        var diff = new int[p1.Dimension];
        for (int i = 0; i < p1.Dimension; i++)
        {
            diff[i] = checked(p1._coordinates[i] - p2._coordinates[i]);
        }

        return new Vector(diff);
    }

    public bool Equals(Point? other)
    {
        return other is not null
            && Dimension == other.Dimension
            && _coordinates.SequenceEqual(other._coordinates);
    }

    public override bool Equals(object? obj)
    {
        return obj is Point other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var coord in _coordinates)
        {
            hash.Add(coord);
        }

        return hash.ToHashCode();
    }

    public static bool operator ==(Point? p1, Point? p2)
    {
        return Equals(p1, p2);
    }

    public static bool operator !=(Point? p1, Point? p2)
    {
        return !Equals(p1, p2);
    }
}
