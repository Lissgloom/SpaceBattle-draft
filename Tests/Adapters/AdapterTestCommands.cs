using SpaceBattle.Lib;
namespace SpaceBattle.Tests;
public sealed class AdapterTestMoveCommand(IMoving target) : ICommand
{
    public void Execute() => target.Position += target.Velocity;
}
public sealed class AdapterTestRotateCommand(IRotating target) : ICommand
{
    public void Execute() => target.Angle += target.AngularVelocity;
}
