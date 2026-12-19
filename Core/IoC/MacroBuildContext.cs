namespace SpaceBattle.Lib;

internal sealed class MacroBuildContext
{
    private const int MaxDepth = 64;
    private readonly List<string> _path = [];

    internal bool IsActive => _path.Count > 0;

    internal ICommand Build(string spec, Func<ICommand> build)
    {
        if (_path.Contains(spec, StringComparer.Ordinal))
            throw new InvalidOperationException($"Macro cycle: {string.Join(" -> ", _path.Append(spec))}.");
        if (_path.Count >= MaxDepth)
            throw new InvalidOperationException($"Macro depth exceeds {MaxDepth}: {string.Join(" -> ", _path.Append(spec))}.");

        _path.Add(spec);
        try { return build(); }
        finally { _path.RemoveAt(_path.Count - 1); }
    }
}
