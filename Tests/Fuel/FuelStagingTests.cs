using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FuelStagingTests : IocFixture
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void FuelAndPositionStayPrivateUntilTheStagedMoveCommits(bool failMove, bool failCommit, bool direct = false)
    {
        var start = new Point(4, 5);
        var velocity = new Vector(2, 1);
        var basic = new GameItem(new Dictionary<string, object> { ["fuel"] = 10, ["position"] = start });
        var error = new InvalidOperationException(failCommit ? "Commit rejected" : "Move rejected");
        var storage = new Moq.Mock<IAtomicGameItem>(Moq.MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(Moq.It.IsAny<string>())).Returns(basic.GetProperty);
        var external = 0;
        storage.Setup(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>())).Callback<IReadOnlyDictionary<string, object>>(changes =>
        {
            Assert.Equal(2, changes.Count);
            Assert.Equal(7, changes["fuel"]);
            Assert.Equal(new Point(6, 6), changes["position"]);
            Assert.Equal(10, basic.GetProperty("fuel"));
            Assert.Equal(start, basic.GetProperty("position"));
            Assert.Equal(1, external);
            if (failCommit) throw error;
            basic.Publish(changes);
        });
        var item = new TransactionalGameItem(storage.Object);
        var moveCalls = 0;
        void Bind(string key, Func<IGameItem, object> factory) => IoC.Resolve<ICommand>("IoC.Register", key,
            args => factory(Assert.IsAssignableFrom<IGameItem>(Assert.Single(args)))).Execute();

        Bind("Adapters.IFuelCheckable", x => new FuelRole(x));
        Bind("Adapters.IFuelBurnable", x => new FuelRole(x));
        Bind("Adapters.IMoving", x => new MotionRole(x, velocity));
        Bind("Commands.Move", x => new MoveStep(transaction =>
        {
            moveCalls++;
            transaction.OnRollback(() => external--);
            external++;
            Assert.Equal(7, x.GetProperty("fuel"));
            var motion = new MotionRole(x, velocity);
            motion.Position += motion.Velocity;
            Assert.Equal(new Point(6, 6), x.GetProperty("position"));
            Assert.Equal(10, basic.GetProperty("fuel"));
            Assert.Equal(start, basic.GetProperty("position"));
            var reader = Task.Factory.StartNew(() => (item.GetProperty("fuel"), item.GetProperty("position")),
                CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            Assert.Equal(((object)10, (object)start), reader.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult());
            if (failMove) throw error;
        }));

        new RegisterIoCDependencyFuelCommand().Execute();
        var macro = IoC.Resolve<ICommand>("Macro.MoveWithFuel", item);
        var fail = failMove || failCommit;
        Action execute = direct ? macro.Execute : () => item.ExecuteInTransaction(macro);
        if (fail) Assert.Same(error, Assert.Throws<InvalidOperationException>(execute));
        else execute();
        Assert.Equal(1, moveCalls);
        Assert.Equal(fail ? 10 : 7, basic.GetProperty("fuel"));
        Assert.Equal(fail ? start : new Point(6, 6), basic.GetProperty("position"));
        Assert.Equal(fail ? 0 : 1, external);
        storage.Verify(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>()), failMove ? Moq.Times.Never() : Moq.Times.Once());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NestedMoveRejectsUnstagedTargetsBeforeWriting(bool shared)
    {
        var start = new Point(4, 5);
        var item = new GameItem(new Dictionary<string, object>
        {
            ["Position"] = start, ["Angle"] = new Angle(2), ["Speed"] = 10,
            ["Fuel"] = 8, ["FuelConsumption"] = 3
        });
        new RegisterIoCDependencyFuelCommand().Execute();
        FuelMovementContractTests.RegisterMove();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelCheckable", args => new ScalarFuelRole((IGameItem)args[0])).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelBurnable", args => new ScalarFuelRole((IGameItem)args[0])).Execute();
        IGameItem target = shared ? new TransactionalGameItem(item) : item;
        var operation = Assert.IsAssignableFrom<ITransactionalOperation>(IoC.Resolve<ICommand>("Macro.MoveWithFuel", target));
        Assert.Throws<InvalidOperationException>(new TransactionalMacroCommand([operation]).Execute);
        Assert.Equal(8, item.GetProperty("Fuel"));
        Assert.Equal(start, item.GetProperty("Position"));
    }

    [Fact]
    public void AtomicItemMovesUsingOnlyItsScalarSpeedAndAngle()
    {
        var item = new GameItem(new Dictionary<string, object>
        {
            ["Position"] = new Point(4, 5), ["Angle"] = new Angle(2), ["Speed"] = 10,
            ["Fuel"] = 8, ["FuelConsumption"] = 3
        });
        new RegisterIoCDependencyFuelCommand().Execute();
        FuelMovementContractTests.RegisterMove();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelCheckable", args => new ScalarFuelRole((IGameItem)args[0])).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelBurnable", args => new ScalarFuelRole((IGameItem)args[0])).Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<Vector>("Fuel.Velocity.FromScalar", new object()));
        IoC.Resolve<ICommand>("Macro.MoveWithFuel", item).Execute();
        Assert.Equal(new Point(4, 15), item.GetProperty("Position"));
        Assert.Equal(5, item.GetProperty("Fuel"));
        Assert.Throws<KeyNotFoundException>(() => item.GetProperty("Velocity"));
    }

    internal sealed class ScalarFuelRole(IGameItem item) : IFuelCheckable, IFuelBurnable
    {
        public int Consumption => (int)item.GetProperty("FuelConsumption");
        public int Fuel { get => (int)item.GetProperty("Fuel"); set => item.SetProperty("Fuel", value); }
    }

    private sealed class MoveStep(Action<ITransactionContext> run) : ICommand, ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction) => run(transaction);
        public void Execute() => throw new InvalidOperationException("Expected a shared transaction.");
    }

    private sealed class FuelRole(IGameItem item) : IFuelCheckable, IFuelBurnable
    {
        public int Consumption => 3;
        public int Fuel { get => (int)item.GetProperty("fuel"); set => item.SetProperty("fuel", value); }
    }

    private sealed class MotionRole(IGameItem item, Vector velocity) : IMoving
    {
        public Vector Velocity => velocity;
        public Point Position { get => (Point)item.GetProperty("position"); set => item.SetProperty("position", value); }
    }
}