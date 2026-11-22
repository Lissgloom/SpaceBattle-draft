namespace SpaceBattle.Lib;

public interface ICollisionFileReadable
{
    string FilePath { get; }
    IEnumerable<(int, int, int, int)> Quads { set; }
}
