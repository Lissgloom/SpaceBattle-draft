namespace SpaceBattle.Lib;

/// <summary>Immutable N-dimensional displacement and relative velocity, in long coordinates.</summary>
public sealed class CollisionState : IEquatable<CollisionState>
{
    private readonly long[] _position;
    private readonly long[] _velocity;
    public CollisionState(IEnumerable<long> position, IEnumerable<long> velocity)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(velocity);
        _position = position.ToArray(); _velocity = velocity.ToArray();
        if (_position.Length == 0 || _position.Length != _velocity.Length)
            throw new ArgumentException("Expected equal nonzero dimensions.");
    }
    public int Dimension => _position.Length;
    public long Position(int axis) => _position[axis];
    public long Velocity(int axis) => _velocity[axis];
    public bool Equals(CollisionState? other) => other is not null && _position.SequenceEqual(other._position) && _velocity.SequenceEqual(other._velocity);
    public override bool Equals(object? obj) => obj is CollisionState state && Equals(state);
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var coordinate in _position) hash.Add(coordinate);
        foreach (var coordinate in _velocity) hash.Add(coordinate);
        return hash.ToHashCode();
    }
}
