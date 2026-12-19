namespace SpaceBattle.Lib;

public class WriteCollisionInfoFileCommand : ICommand
{
    private readonly ICollisionFileWritable _context;

    public WriteCollisionInfoFileCommand(ICollisionFileWritable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var filePath = _context.FilePath;
        var states = _context.RelativeStates;

        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(states);

        var lines = states.Select(s => FormattableString.Invariant($"{s.Item1},{s.Item2},{s.Item3},{s.Item4}")).ToArray();
        File.WriteAllLines(filePath, lines);
    }
}
