using SpaceBattle.Lib;
namespace SpaceBattle.Tests;
public sealed class AdapterTestMoveCommand(IMoving target) : ICommand
{
    private readonly IMoving _target = target ?? throw new ArgumentNullException(nameof(target));
    public void Execute() => _target.Position += _target.Velocity;
}
public sealed class AdapterTestRotateCommand(IRotating target) : ICommand
{
    public void Execute() => target.Angle += target.AngularVelocity;
}

public interface IAdapterTestBase { int Value { get; } }
public interface IAdapterTestIntermediate : IAdapterTestBase;
public interface IAdapterTestOtherBranch : IAdapterTestBase;
public interface IAdapterTestDerived : IAdapterTestIntermediate, IAdapterTestOtherBranch;

public sealed class AdapterTestDerivedCommand(IAdapterTestDerived target) : ICommand
{
    public void Execute() => _ = target.Value;
}

public sealed class AdapterTestSharedCommand(IAdapterTestDerived target) : ICommand
{
    public void Execute() => _ = target.Value;
}
