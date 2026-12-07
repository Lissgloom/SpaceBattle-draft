using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class FuelTests : IocFixture
{
    private static IFuelCheckable AsCheck(Mock<IFuelBurnable> target)
    {
        var check = new Mock<IFuelCheckable>();
        check.SetupGet(x => x.Fuel).Returns(() => target.Object.Fuel);
        check.SetupGet(x => x.Consumption).Returns(() => target.Object.Consumption);
        return check.Object;
    }
    [Theory][InlineData(10, 3, 7)][InlineData(3, 3, 0)][InlineData(0, 0, 0)] public void BurningUsesCheckedAmount(int fuel, int consumption, int remaining) { var target = new Mock<IFuelBurnable>(); target.SetupProperty(x => x.Fuel, fuel); target.SetupGet(x => x.Consumption).Returns(consumption); new CheckFuelCommand(AsCheck(target)).Execute(); new BurnFuelCommand(target.Object).Execute(); Assert.Equal(remaining, target.Object.Fuel); }
    [Fact] public void InsufficientFuelAndNegativeConsumptionFail() { var target = new Mock<IFuelBurnable>(); target.SetupGet(x => x.Consumption).Returns(1); Assert.Throws<InvalidOperationException>(() => new CheckFuelCommand(AsCheck(target)).Execute()); Assert.Throws<InvalidOperationException>(() => new BurnFuelCommand(target.Object).Execute()); target.SetupGet(x => x.Consumption).Returns(-1); Assert.Throws<ArgumentOutOfRangeException>(() => new BurnFuelCommand(target.Object).Execute()); }
    [Fact] public void RefuelRespectsCapacity() { var target = new Mock<IRefuelable>(); target.SetupProperty(x => x.Fuel, 8); target.SetupGet(x => x.Capacity).Returns(10); target.SetupGet(x => x.Amount).Returns(2); new RefuelCommand(target.Object).Execute(); Assert.Equal(10, target.Object.Fuel); Assert.Throws<ArgumentOutOfRangeException>(() => new RefuelCommand(target.Object).Execute()); }
    [Theory]
    [InlineData(0)] // success
    [InlineData(1)] // dimension mismatch
    [InlineData(2)] // overflow
    [InlineData(3)] // partially applied setter failure
    [InlineData(4)] // insufficient fuel
    public void MoveWithFuelUsesTransactionalPlan(int scenario)
    {
        var start = new Point(scenario == 2 ? int.MaxValue : 5, 0);
        var target = new FuelMovementTarget(start, scenario == 1 ? new Vector(1) : new Vector(1, 0), scenario == 3);
        target.Fuel = scenario == 4 ? 0 : 10;
        new RegisterIoCDependencyFuelCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelCheckable", _ => target).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelBurnable", _ => target).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IMoving", _ => target).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.Move", _ => new ActionCommand(() =>
        {
            Assert.Equal(7, target.Fuel);
            target.Position += target.Velocity;
        })).Execute();
        var macro = IoC.Resolve<ICommand>("Macro.MoveWithFuel", target);
        if (scenario == 0)
        {
            macro.Execute();
            Assert.Equal(7, target.Fuel);
            Assert.Equal(new Point(6, 0), target.Position);
            return;
        }

        var error = Record.Exception(macro.Execute);
        Assert.IsType(scenario switch { 1 => typeof(ArgumentException), 2 => typeof(OverflowException), _ => typeof(InvalidOperationException) }, error);
        Assert.Equal(scenario == 4 ? 0 : 10, target.Fuel);
        Assert.Same(start, target.Position);
    }

    private sealed class FuelMovementTarget(Point initial, Vector velocity, bool fail) : IFuelCheckable, IFuelBurnable, IMoving
    {
        private Point _position = initial;
        private readonly Point _initial = initial;
        public int Fuel { get; set; }
        public int Consumption => 3;
        public Vector Velocity => velocity;
        public Point Position
        {
            get => _position;
            set
            {
                _position = value;
                if (fail && !ReferenceEquals(value, _initial)) throw new InvalidOperationException("Setter failed after assignment.");
            }
        }
    }
    [Fact] public void VelocityIsResolvedFromAngleAndScalar() { new RegisterIoCDependencyVelocityStrategyCommand().Execute(); Assert.Equal(new Vector(0, 10), IoC.Resolve<Vector>("Strategies.Velocity", new Angle(2), 10)); Assert.Throws<ArgumentOutOfRangeException>(() => new VelocityStrategy().Resolve(new Angle(0), -1)); Assert.Throws<ArgumentNullException>(() => new VelocityStrategy().Resolve(null!, 1)); Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Strategies.Velocity")); }
}
