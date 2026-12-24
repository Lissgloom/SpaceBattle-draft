namespace SpaceBattle.Lib;
public sealed class CollisionTree
{
    private readonly HashSet<CollisionState> _states = [];
    public CollisionTree(IEnumerable<(int, int, int, int)> states)
    { ArgumentNullException.ThrowIfNull(states); foreach (var state in states) Add(state); }
    public void Add((int, int, int, int) state) => Add(new CollisionState([state.Item1, state.Item2], [state.Item3, state.Item4]));
    public void Add(CollisionState state) { ArgumentNullException.ThrowIfNull(state); _states.Add(state); }
    public bool Contains((int, int, int, int) state) => Contains(new CollisionState([state.Item1, state.Item2], [state.Item3, state.Item4]));
    public bool Contains(CollisionState state) { ArgumentNullException.ThrowIfNull(state); return _states.Contains(state); }
}
