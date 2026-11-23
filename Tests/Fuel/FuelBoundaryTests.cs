using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class FuelBoundaryTests : IocFixture
{
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 1)]
    public void FailureDoesNotBurn(int fuel, int consumption)
    {
        var target = new Mock<IFuelBurnable>();
        target.SetupGet(x => x.Fuel).Returns(fuel);
        target.SetupGet(x => x.Consumption).Returns(consumption);
        Assert.ThrowsAny<Exception>(() => new BurnFuelCommand(target.Object).Execute());
        target.VerifySet(x => x.Fuel = It.IsAny<int>(), Times.Never);
        var readable = new Mock<IFuelCheckable>();
        readable.SetupGet(x => x.Fuel).Returns(fuel);
        readable.SetupGet(x => x.Consumption).Returns(consumption);
        Assert.ThrowsAny<Exception>(() => new CheckFuelCommand(readable.Object).Execute());
    }

    [Theory]
    [InlineData(-1, 10, 1)]
    [InlineData(11, 10, 0)]
    [InlineData(0, 10, -1)]
    public void InvalidRefillDoesNotWrite(int fuel, int capacity, int amount)
    {
        var target = new Mock<IRefuelable>();
        target.SetupGet(x => x.Fuel).Returns(fuel);
        target.SetupGet(x => x.Capacity).Returns(capacity);
        target.SetupGet(x => x.Amount).Returns(amount);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RefuelCommand(target.Object).Execute());
        target.VerifySet(x => x.Fuel = It.IsAny<int>(), Times.Never);
    }

    [Fact] public void EachFactoryUsesItsOwnNarrowAdapter()
    {
        new RegisterIoCDependencyFuelCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelCheckable", _ => new Mock<IFuelCheckable>().Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelBurnable", _ => new Mock<IFuelBurnable>().Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IRefuelable", _ => new Mock<IRefuelable>().Object).Execute();
        foreach (var key in new[] { "Commands.CheckFuel", "Commands.BurnFuel", "Commands.Refuel" })
        {
            Assert.NotNull(IoC.Resolve<ICommand>(key, new GameItem()));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, (object)null!));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, new GameItem(), new GameItem()));
        }
        new RegisterIoCDependencyVelocityStrategyCommand().Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Strategies.Velocity", "wrong", 1));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Strategies.Velocity", new Angle(0), "wrong"));
    }
}