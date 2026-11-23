namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyVelocityStrategyCommand : ICommand
{
    public void Execute() { IoC.Resolve<ICommand>("IoC.Register", "Strategies.Velocity", (object[] args) => args.Length == 2 && args[0] is Angle angle && args[1] is int speed ? new VelocityStrategy().Resolve(angle, speed) : throw new ArgumentException("Expected angle and speed.")).Execute(); }

}
