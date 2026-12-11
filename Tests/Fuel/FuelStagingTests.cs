using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FuelStagingTests : IocFixture
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void FuelAndPositionStayPrivateUntilTheStagedMoveCommits(bool failMove, bool failCommit)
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
            if (failMove) throw error;
        }));

        new RegisterIoCDependencyFuelCommand().Execute();
        var macro = IoC.Resolve<ICommand>("Macro.MoveWithFuel", item);
        var fail = failMove || failCommit;
        if (fail) Assert.Same(error, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(macro)));
        else item.ExecuteInTransaction(macro);
        Assert.Equal(1, moveCalls);
        Assert.Equal(fail ? 10 : 7, basic.GetProperty("fuel"));
        Assert.Equal(fail ? start : new Point(6, 6), basic.GetProperty("position"));
        Assert.Equal(fail ? 0 : 1, external);
        storage.Verify(x => x.Publish(Moq.It.IsAny<IReadOnlyDictionary<string, object>>()), failMove ? Moq.Times.Never() : Moq.Times.Once());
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