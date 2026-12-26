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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectedDoubleBurnNeverWritesThroughJournal(bool rejectPublish)
    {
        RegisterMove();
        Register("Adapters.IFuelCheckable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        Register("Adapters.IFuelBurnable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        new RegisterIoCDependencyFuelCommand().Execute();
        var start = new Point(4, 5);
        var raw = new GameItem(new Dictionary<string, object>
        {
            ["Position"] = start, ["Fuel"] = 8, ["FuelConsumption"] = 3, ["Speed"] = 10, ["Angle"] = new Angle(2)
        });
        var error = new InvalidOperationException("Rejected");
        var storage = new Mock<IAtomicGameItem>();
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        storage.Setup(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>())).Callback<string, object>(raw.SetProperty);
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>())).Throws(error);
        var item = new TransactionalGameItem(storage.Object);
        var turn = new MacroCommand([
            IoC.Resolve<ICommand>("Commands.BurnFuel", item),
            IoC.Resolve<ICommand>("Macro.MoveWithFuel", item),
            new ActionCommand(() =>
            {
                Assert.Equal(2, item.GetProperty("Fuel"));
                Assert.Equal(new Point(4, 15), item.GetProperty("Position"));
                if (!rejectPublish) throw error;
            })
        ]);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(turn)));
        Assert.Equal(8, raw.GetProperty("Fuel"));
        Assert.Equal(start, raw.GetProperty("Position"));
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), rejectPublish ? Times.Once() : Times.Never());
    }

    [Fact]
    public void ExternalWritesAreCompensatedInReverseOrder()
    {
        RegisterMove();
        Register("Adapters.IFuelCheckable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        Register("Adapters.IFuelBurnable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        new RegisterIoCDependencyFuelCommand().Execute();
        var raw = new GameItem(new Dictionary<string, object>
        {
            ["Position"] = new Point(4, 5), ["Fuel"] = 8, ["FuelConsumption"] = 3, ["Speed"] = 10, ["Angle"] = new Angle(2)
        });
        var writes = new List<string>();
        var external = new Mock<IGameItem>();
        external.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        external.Setup(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()))
            .Callback<string, object>((key, value) => { writes.Add(key); raw.SetProperty(key, value); });
        var move = IoC.Resolve<ICommand>("Macro.MoveWithFuel", external.Object);
        var plan = new MacroCommand([move, new ActionCommand(() => throw new InvalidOperationException())]);
        Assert.Throws<InvalidOperationException>(() => new TransactionalGameItem(new GameItem()).ExecuteInTransaction(plan));
        Assert.Equal(["Fuel", "Position", "Position", "Fuel"], writes);
        Assert.Equal(8, raw.GetProperty("Fuel"));
        Assert.Equal(new Point(4, 5), raw.GetProperty("Position"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Boundary7_NoWriteOnRejectedStore(bool failingTail)
    {
        var (raw, storage, _) = SetupMotion(false, 5);
        var rejection = new InvalidOperationException("Publish rejected");
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>())).Throws(rejection);
        var move = IoC.Resolve<ICommand>("Macro.MoveWithFuel", storage.Object);
        Assert.Same(rejection, Assert.Throws<InvalidOperationException>(move.Execute));
        AssertUnchanged();

        var steps = DirectSteps(storage.Object);
        var last = new Mock<ITransactionalOperation>();
        last.Setup(x => x.Apply(It.IsAny<ITransactionContext>())).Throws(new ApplicationException("Unexpected tail"));
        if (failingTail) steps.Add(last.Object);
        var direct = IoC.Resolve<ICommand>("Commands.TransactionalMacro", steps);
        Assert.Throws<InvalidOperationException>(direct.Execute);
        last.Verify(x => x.Apply(It.IsAny<ITransactionContext>()), Times.Never);
        AssertUnchanged();

        void AssertUnchanged()
        {
            Assert.Equal(8, raw.GetProperty("Fuel"));
            Assert.Equal(new Point(4, 5), raw.GetProperty("Position"));
            storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
            storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Once);
        }
    }

    [Theory]
    [InlineData("Fuel.Transaction.Check")]
    [InlineData("Fuel.Transaction.Burn")]
    [InlineData("Fuel.Transaction.Move")]
    public void DirectAtomicStepRequiresJournal(string key)
    {
        var (_, storage, _) = SetupMotion(true, 5);
        var step = IoC.Resolve<ITransactionalOperation>(key, storage.Object);
        var error = Assert.Throws<InvalidOperationException>(new TransactionalMacroCommand([step]).Execute);
        Assert.Contains("TransactionalGameItem", error.Message);
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Never);
    }

    [Fact]
    public void DirectStepsPublishTogetherInsideSharedJournal()
    {
        var (raw, storage, item) = SetupMotion(false, 5);
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(raw.Publish);
        item.ExecuteInTransaction(IoC.Resolve<ICommand>("Commands.TransactionalMacro", DirectSteps(item)));
        Assert.Equal(5, raw.GetProperty("Fuel"));
        Assert.Equal(new Point(4, 15), raw.GetProperty("Position"));
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Once);
    }

    private static List<ITransactionalOperation> DirectSteps(IGameItem item) =>
        IoC.Resolve<string[]>("Specs.MoveWithFuel").Select(key => IoC.Resolve<ITransactionalOperation>(key, item)).ToList();

    [Theory]
    [InlineData("Commands.CheckFuel")]
    [InlineData("Commands.BurnFuel")]
    public void NegativeConsumptionNamesTheInvalidParameter(string key)
    {
        var (raw, storage, _) = SetupMotion(false, 5);
        raw.SetProperty("FuelConsumption", -1);
        var command = IoC.Resolve<ICommand>(key, storage.Object);
        Assert.Throws<ArgumentOutOfRangeException>("Consumption", command.Execute);
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData("Fuel.Transaction.Check")]
    [InlineData("Fuel.Transaction.Burn")]
    [InlineData("Fuel.Transaction.Move")]
    public void DirectStepRequiresOpenJournal(string key)
    {
        var (raw, storage, item) = SetupMotion(false, 5);
        var failure = new InvalidOperationException("Second step");
        var last = new Mock<ITransactionalOperation>();
        last.Setup(x => x.Apply(It.IsAny<ITransactionContext>())).Throws(failure);
        ITransactionalOperation[] steps = [IoC.Resolve<ITransactionalOperation>(key, item), last.Object];
        var macro = IoC.Resolve<ICommand>("Commands.TransactionalMacro", (object)steps);
        var error = Assert.Throws<InvalidOperationException>(macro.Execute);
        Assert.Equal((8, 4, 5), ((int)raw.GetProperty("Fuel"), ((Point)raw.GetProperty("Position"))[0],
            ((Point)raw.GetProperty("Position"))[1]));
        Assert.NotSame(failure, error);
        last.Verify(x => x.Apply(It.IsAny<ITransactionContext>()), Times.Never);
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void DoubleBurnRetriesAfterFailure(bool scalar, bool rejectPublish)
    {
        var (raw, storage, item) = SetupMotion(scalar, 5);
        var reject = true;
        var error = new InvalidOperationException("Rejected");
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(changes =>
            {
                if (reject) throw error;
                raw.Publish(changes);
            });
        var turn = new MacroCommand([
            IoC.Resolve<ICommand>("Commands.BurnFuel", item),
            new ActionCommand(() =>
            {
                Assert.Equal(5, item.GetProperty("Fuel"));
                Assert.Equal(8, raw.GetProperty("Fuel"));
            }),
            IoC.Resolve<ICommand>("Macro.MoveWithFuel", item),
            new ActionCommand(() =>
            {
                Assert.Equal(2, item.GetProperty("Fuel"));
                Assert.Equal(new Point(4, 15), item.GetProperty("Position"));
                Assert.Equal(8, raw.GetProperty("Fuel"));
                Assert.Equal(new Point(4, 5), raw.GetProperty("Position"));
                if (reject && !rejectPublish) throw error;
            })
        ]);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(turn)));
        Assert.Equal(8, raw.GetProperty("Fuel"));
        Assert.Equal(new Point(4, 5), raw.GetProperty("Position"));
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), rejectPublish ? Times.Once() : Times.Never());
        reject = false;
        item.ExecuteInTransaction(turn);
        Assert.Equal(2, raw.GetProperty("Fuel"));
        Assert.Equal(new Point(4, 15), raw.GetProperty("Position"));
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OverflowRollsBackBothBurns(bool scalar)
    {
        var (raw, storage, item) = SetupMotion(scalar, int.MaxValue);
        var turn = new MacroCommand([
            IoC.Resolve<ICommand>("Commands.BurnFuel", item),
            IoC.Resolve<ICommand>("Macro.MoveWithFuel", item)
        ]);
        Assert.Throws<OverflowException>(() => item.ExecuteInTransaction(turn));
        Assert.Equal(8, raw.GetProperty("Fuel"));
        Assert.Equal(new Point(4, int.MaxValue), raw.GetProperty("Position"));
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Never);
    }

    private static (GameItem, Mock<IAtomicGameItem>, TransactionalGameItem) SetupMotion(bool scalar, int y)
    {
        RegisterMove();
        Register("Adapters.IFuelCheckable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        Register("Adapters.IFuelBurnable", a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0]));
        Register("Adapters.IMoving", a => new VectorRole((IGameItem)a[0]));
        new RegisterIoCDependencyFuelCommand().Execute();
        var raw = new GameItem(new Dictionary<string, object>
        {
            ["Position"] = new Point(4, y), ["Fuel"] = 8, ["FuelConsumption"] = 3
        });
        if (scalar)
        {
            raw.SetProperty("Speed", 10);
            raw.SetProperty("Angle", new Angle(0) + new Angle(2));
        }
        else raw.SetProperty("Velocity", new Vector(0, 10));
        var storage = new Mock<IAtomicGameItem>();
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        storage.Setup(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>())).Callback<string, object>(raw.SetProperty);
        return (raw, storage, new TransactionalGameItem(storage.Object));
    }

    private sealed class VectorRole(IGameItem item) : IMoving
    {
        public Vector Velocity => (Vector)item.GetProperty("Velocity");
        public Point Position { get => (Point)item.GetProperty("Position"); set => item.SetProperty("Position", value); }
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}
