using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class FuelMovementContractTests : IocFixture
{
    internal static void RegisterMove() =>
        Register("Commands.Move", args =>
        {
            var target = Assert.Single(args);
            var moving = target as IMoving ?? IoC.Resolve<IMoving>("Adapters.IMoving", target);
            return new ActionCommand(() => moving.Position += moving.Velocity);
        });

    [Theory]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public void EquivalentVelocitiesPublishIdenticalChangesOrNothing(int y)
    {
        RegisterMove();
        Register("Adapters.IFuelCheckable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        Register("Adapters.IFuelBurnable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        Register("Adapters.IMoving", a => new VectorRole((IGameItem)a[0]));
        new RegisterIoCDependencyFuelCommand().Execute();
        foreach (var scalar in new[] { false, true })
        {
            var start = new Point(4, y);
            var item = new GameItem(new Dictionary<string, object>
            {
                ["Position"] = start, ["Fuel"] = 8, ["FuelConsumption"] = 3
            });
            if (scalar)
            {
                item.SetProperty("Angle", new Angle(2));
                item.SetProperty("Speed", 10);
            }
            else item.SetProperty("Velocity", new Vector(0, 10));
            var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
            storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(item.GetProperty);
            storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
                .Callback<IReadOnlyDictionary<string, object>>(item.Publish);
            var macro = IoC.Resolve<ICommand>("Macro.MoveWithFuel", storage.Object);
            if (y == int.MaxValue) Assert.Throws<OverflowException>(macro.Execute);
            else macro.Execute();
            Assert.Equal(y == int.MaxValue ? 8 : 5, item.GetProperty("Fuel"));
            Assert.Equal(y == int.MaxValue ? start : new Point(4, 15), item.GetProperty("Position"));
            storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()),
                y == int.MaxValue ? Times.Never() : Times.Once());
        }
    }

    private sealed class VectorRole(IGameItem item) : IMoving
    {
        public Vector Velocity => (Vector)item.GetProperty("Velocity");
        public Point Position { get => (Point)item.GetProperty("Position"); set => item.SetProperty("Position", value); }
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}
