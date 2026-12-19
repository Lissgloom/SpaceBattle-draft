namespace SpaceBattle.Lib;

public interface ICollisionFileWritable
{
    string FilePath { get; }
    IEnumerable<(int, int, int, int)> RelativeStates { get; }
}
