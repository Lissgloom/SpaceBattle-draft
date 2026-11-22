using System.Globalization;

namespace SpaceBattle.Lib;

public class ReadCollisionInfoFileCommand : ICommand
{
    private static readonly char[] Separators = [',', ' ', '\t', ';'];
    private readonly ICollisionFileReadable _context;

    public ReadCollisionInfoFileCommand(ICollisionFileReadable context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public void Execute()
    {
        var filePath = _context.FilePath;
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        _context.Quads = File.ReadAllLines(filePath)
            .Select(line => line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            .Where(parts => parts.Length == 4)
            .Select(parts => (
                int.Parse(parts[0], CultureInfo.InvariantCulture),
                int.Parse(parts[1], CultureInfo.InvariantCulture),
                int.Parse(parts[2], CultureInfo.InvariantCulture),
                int.Parse(parts[3], CultureInfo.InvariantCulture)))
            .ToList();
    }
}
