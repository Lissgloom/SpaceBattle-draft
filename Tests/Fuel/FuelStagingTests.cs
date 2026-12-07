using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FuelStagingTests : IocFixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FuelAndPositionStayPrivateUntilTheStagedMoveCommits(bool fail)
    {
        var start = new Point(4, 5);
        var velocity = new Vector(2, 1);
        var basic = new GameItem(new Dictionary<string, object> { ["fuel"] = 10, ["position"] = start });
        var item = new TransactionalGameItem(basic);
        var error = new InvalidOperationException("Move failed after staging the position");
        var moveCalls = 0;
        void Bind(string key, Func<IGameItem, object> factory) => IoC.Resolve<ICommand>("IoC.Register", key,
            args => factory(Assert.IsAssignableFrom<IGameItem>(Assert.Single(args)))).Execute();

        Bind("Adapters.IFuelCheckable", x => new FuelRole(x));
        Bind("Adapters.IFuelBurnable", x => new FuelRole(x));
        Bind("Adapters.IMoving", x => new MotionRole(x, velocity));
        // Fuel has no dependency on the move branch; the host supplies the command for its motion role.
        Bind("Commands.Move", x => new ActionCommand(() =>
        {
            moveCalls++;
            Assert.Equal(7, x.GetProperty("fuel"));
            var motion = new MotionRole(x, velocity);
            motion.Position += motion.Velocity;
            Assert.Equal(new Point(6, 6), x.GetProperty("position"));
            Assert.Equal(10, basic.GetProperty("fuel"));
            Assert.Equal(start, basic.GetProperty("position"));
            if (fail) throw error;
        }));

        new RegisterIoCDependencyFuelCommand().Execute();
        var macro = IoC.Resolve<ICommand>("Macro.MoveWithFuel", item);
        if (fail) Assert.Same(error, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(macro)));
        else item.ExecuteInTransaction(macro);
        Assert.Equal(1, moveCalls);
        Assert.Equal(fail ? 10 : 7, basic.GetProperty("fuel"));
        Assert.Equal(fail ? start : new Point(6, 6), basic.GetProperty("position"));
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