namespace SpaceBattle.Lib;

public sealed class Vector : IEquatable<Vector>
{
    private readonly int[] _coordinates;

    public Vector(params int[] coordinates)
    {
        ArgumentNullException.ThrowIfNull(coordinates);

        if (coordinates.Length == 0)
        {
            throw new ArgumentException("Vector must have at least one coordinate.", nameof(coordinates));
        }

        _coordinates = (int[])coordinates.Clone();
    }

    public int Dimension => _coordinates.Length;

    public int this[int index] => _coordinates[index];

    public static Vector operator +(Vector v1, Vector v2)
    {
        ArgumentNullException.ThrowIfNull(v1);
        ArgumentNullException.ThrowIfNull(v2);

        if (v1.Dimension != v2.Dimension)
        {
            throw new ArgumentException(
                $"Cannot add vectors of different dimensions ({v1.Dimension} and {v2.Dimension}).");
        }

        var sum = new int[v1.Dimension];
        for (int i = 0; i < v1.Dimension; i++)
        {
            sum[i] = checked(v1._coordinates[i] + v2._coordinates[i]);
        }

        return new Vector(sum);
    }

    public bool Equals(Vector? other)
    {
        return other is not null
            && Dimension == other.Dimension
            && _coordinates.SequenceEqual(other._coordinates);
    }

    public override bool Equals(object? obj)
    {
        return obj is Vector other && Equals(other);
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

    public static bool operator ==(Vector? v1, Vector? v2)
    {
        return Equals(v1, v2);
    }

    public static bool operator !=(Vector? v1, Vector? v2)
    {
        return !Equals(v1, v2);
    }
}
