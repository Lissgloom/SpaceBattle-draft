namespace SpaceBattle.Lib;

public sealed class BuildCollisionIndexCommand : ICommand
{
    private readonly ICollisionIndexBuildable _context;

    public BuildCollisionIndexCommand(ICollisionIndexBuildable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var states = _context.RelativeStates;
        ArgumentNullException.ThrowIfNull(states);
        var index = new CollisionTree([]);
        foreach (var state in states) index.Add(state);
        _context.Index = index;
    }
}