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
    [Fact] public void MacroOrderIsConfiguredAndStopsOnFailure() { new RegisterIoCDependencyMacroCommand().Execute(); new RegisterIoCDependencyFuelCommand().Execute(); var order = new List<string>(); foreach (var key in new[] { "CheckFuel", "BurnFuel", "Move" }) { var name = key; IoC.Resolve<ICommand>("IoC.Register", "Commands." + name, (object[] _) => new ActionCommand(() => order.Add(name))).Execute(); } IoC.Resolve<ICommand>("Macro.MoveWithFuel", new GameItem()).Execute(); Assert.Equal(new[] { "CheckFuel", "BurnFuel", "Move" }, order); order.Clear(); IoC.Resolve<ICommand>("IoC.Register", "Commands.CheckFuel", (object[] _) => new ActionCommand(() => throw new InvalidOperationException())).Execute(); Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Macro.MoveWithFuel", new GameItem()).Execute()); Assert.Empty(order); }
    [Fact] public void VelocityIsResolvedFromAngleAndScalar() { new RegisterIoCDependencyVelocityStrategyCommand().Execute(); Assert.Equal(new Vector(0, 10), IoC.Resolve<Vector>("Strategies.Velocity", new Angle(2), 10)); Assert.Throws<ArgumentOutOfRangeException>(() => new VelocityStrategy().Resolve(new Angle(0), -1)); Assert.Throws<ArgumentNullException>(() => new VelocityStrategy().Resolve(null!, 1)); Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Strategies.Velocity")); }
}
