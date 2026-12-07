namespace SpaceBattle.Lib;

public interface ICollisionCandidateProvider
{
    IReadOnlyCollection<ICollisionObject> GetCandidates(ICollisionObject target);
}

public interface ISpatialGridWriter
{
    void Upsert(ICollisionObject item);
    bool Remove(ICollisionObject item);
}

// Worker-owned index. Publish position changes with Upsert before checking collisions.
public sealed class SpatialGridIndex : ICollisionCandidateProvider, ISpatialGridWriter
{
    private readonly int _dimension;
    private readonly int _cellSize;
    private readonly Dictionary<string, HashSet<ICollisionObject>> _cells = new(StringComparer.Ordinal);
    private readonly Dictionary<ICollisionObject, string> _locations = new(ReferenceEqualityComparer.Instance);

    public SpatialGridIndex(int dimension, int cellSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dimension);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSize);
        _dimension = dimension;
        _cellSize = cellSize;
    }

    public void Upsert(ICollisionObject item)
    {
        var key = Key(Coordinates(item));
        if (_locations.TryGetValue(item, out var previous))
        {
            if (previous == key) return;
            RemoveFromCell(item, previous);
        }
        if (!_cells.TryGetValue(key, out var bucket))
            _cells.Add(key, bucket = new HashSet<ICollisionObject>(ReferenceEqualityComparer.Instance));
        bucket.Add(item);
        _locations[item] = key;
    }

    public bool Remove(ICollisionObject item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_locations.Remove(item, out var key)) return false;
        RemoveFromCell(item, key);
        return true;
    }

    private void RemoveFromCell(ICollisionObject item, string key)
    {
        var bucket = _cells[key];
        bucket.Remove(item);
        if (bucket.Count == 0) _cells.Remove(key);
    }

    public IReadOnlyCollection<ICollisionObject> GetCandidates(ICollisionObject target)
    {
        var center = Coordinates(target);
        var neighbor = center.Select(value => value - 1).ToArray();
        var result = new List<ICollisionObject>();
        // Base-three odometer: visit only adjacent keys, without recursion or a 3^d counter.
        while (true)
        {
            if (_cells.TryGetValue(Key(neighbor), out var bucket))
                foreach (var item in bucket)
                    if (!ReferenceEquals(target, item)) result.Add(item);

            int axis = 0;
            while (neighbor[axis] == center[axis] + 1)
            {
                neighbor[axis] = center[axis] - 1;
                if (++axis == _dimension) return result;
            }
            neighbor[axis]++;
        }
    }

    private long[] Coordinates(ICollisionObject item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var position = item.Position;
        ArgumentNullException.ThrowIfNull(position);
        if (position.Dimension != _dimension) throw new ArgumentException("Position dimension does not match the grid.", nameof(item));
        var coordinates = new long[_dimension];
        for (int i = 0; i < _dimension; i++)
        {
            var quotient = Math.DivRem((long)position[i], _cellSize, out var remainder);
            coordinates[i] = remainder < 0 ? quotient - 1 : quotient;
        }
        return coordinates;
    }

    // Invariant signed decimal coordinates separated by commas form an unambiguous value key.
    private static string Key(long[] coordinates) => string.Join(',', coordinates.Select(
        coordinate => coordinate.ToString(System.Globalization.CultureInfo.InvariantCulture)));
}