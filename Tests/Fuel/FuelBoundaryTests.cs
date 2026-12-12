using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class FuelBoundaryTests : IocFixture
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TransactionalMacroUsesTheDevContractInEitherRegistrationOrder(bool devFirst)
    {
        ICommand dev = new RegisterIoCDependencyTransactionalMacroCommand();
        ICommand fuel = new RegisterIoCDependencyFuelCommand();
        (devFirst ? dev : fuel).Execute();
        (devFirst ? fuel : dev).Execute();

        const string key = "Commands.TransactionalMacro";
        var step = new Mock<ITransactionalOperation>(MockBehavior.Strict);
        step.Setup(x => x.Apply(It.IsAny<ITransactionContext>()));
        var plan = new[] { step.Object };
        Assert.IsType<TransactionalMacroCommand>(IoC.Resolve<ICommand>(key, (object)plan)).Execute();
        Assert.IsType<TransactionalMacroCommand>(IoC.Resolve<ICommand>(key, (object)Array.Empty<ITransactionalOperation>())).Execute();
        step.Verify(x => x.Apply(It.IsAny<ITransactionContext>()), Times.Once);
        foreach (var invalid in new object[][] { [], [plan, plan], ["wrong"], [null!] })
        {
            var expected = Assert.Throws<ArgumentException>(() => RegisterIoCDependencyTransactionalMacroCommand.Create(invalid));
            var actual = Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, invalid));
            Assert.Contains(key, actual.Message);
            Assert.Equal(expected.Message, actual.Message);
            Assert.Equal(expected.ParamName, actual.ParamName);
        }
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 1)]
    public void FailureDoesNotBurn(int fuel, int consumption)
    {
        var target = new Mock<IFuelBurnable>();
        target.SetupGet(x => x.Fuel).Returns(fuel);
        target.SetupGet(x => x.Consumption).Returns(consumption);
        var expected = fuel < 0 || consumption < 0 ? typeof(ArgumentOutOfRangeException) : typeof(InvalidOperationException);
        Assert.IsType(expected, Record.Exception(new BurnFuelCommand(target.Object).Execute));
        target.VerifySet(x => x.Fuel = It.IsAny<int>(), Times.Never);
        var readable = new Mock<IFuelCheckable>();
        readable.SetupGet(x => x.Fuel).Returns(fuel);
        readable.SetupGet(x => x.Consumption).Returns(consumption);
        Assert.IsType(expected, Record.Exception(new CheckFuelCommand(readable.Object).Execute));
    }

    [Theory]
    [InlineData(-1, 10, 1)]
    [InlineData(11, 10, 0)]
    [InlineData(0, 10, -1)]
    [InlineData(int.MaxValue, int.MaxValue, 1)]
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
        var calls = 0;
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelCheckable", _ => { calls++; return new Mock<IFuelCheckable>().Object; }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelBurnable", _ => { calls++; return new Mock<IFuelBurnable>().Object; }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IRefuelable", _ => { calls++; return new Mock<IRefuelable>().Object; }).Execute();
        foreach (var key in new[] { "Commands.CheckFuel", "Commands.BurnFuel", "Commands.Refuel" })
        {
            Assert.NotNull(IoC.Resolve<ICommand>(key, new GameItem()));
            var before = calls;
            Assert.Contains(key, Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key)).Message);
            Assert.Contains(key, Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, (object)null!)).Message);
            Assert.Contains(key, Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, new GameItem(), new GameItem())).Message);
            Assert.Equal(before, calls);
        }
        Assert.Equal(3, calls);
        Assert.Contains("Specs.MoveWithFuel", Assert.Throws<ArgumentException>(() => IoC.Resolve<string[]>("Specs.MoveWithFuel", new GameItem())).Message);
        Assert.Contains("Commands.TransactionalMacro", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.TransactionalMacro")).Message);
        foreach (var key in new[] { "Fuel.Transaction.Check", "Fuel.Transaction.Burn", "Fuel.Transaction.Move" })
            Assert.Contains(key, Assert.Throws<ArgumentException>(() => IoC.Resolve<ITransactionalOperation>(key, new GameItem(), new GameItem())).Message);
        Assert.Contains("Macro.MoveWithFuel", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Macro.MoveWithFuel", (object)null!)).Message);
        Assert.Equal(3, calls);
        new RegisterIoCDependencyVelocityStrategyCommand().Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Strategies.Velocity", "wrong", 1));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Strategies.Velocity", new Angle(0), "wrong"));
    }
}