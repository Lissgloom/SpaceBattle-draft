namespace SpaceBattle.Lib;

internal sealed class ScalarFuelMotion(IGameItem item, Func<Vector> velocity) : IMoving
{
    public Vector Velocity => velocity();
    public Point Position { get => (Point)item.GetProperty("Position"); set => item.SetProperty("Position", value); }
}
