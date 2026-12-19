using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class MovementIntegrationTests : IocFixture
{
    [Theory]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public void ConfiguredRotationProducesSameStepForBothVelocityModels(int y)
    {
        var initial = new Point(12, y);
        var item = new GameItem();
        var vector = new Mock<IMoving>();
        vector.SetupProperty(x => x.Position, initial);
        var scalar = new ScalarRole(initial, 3);
        Register("Adapters.IMoving", args =>
        {
            Assert.Same(item, Assert.Single(args));
            return vector.Object;
        });
        Register("Specs.Rotate", _ => new[] { "Turn" });
        Register("Turn", args => new ActionCommand(() =>
        {
            if (ReferenceEquals(args[0], item))
                vector.SetupGet(x => x.Velocity).Returns(new Vector(0, 3));
            else
                ((ScalarRole)args[0]).Direction = new Angle(2);
        }));
        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterIoCDependencyMoveCommand().Execute();
        foreach (var target in new object[] { item, scalar })
        {
            new CreateMacroCommandStrategy("Specs.Rotate").Resolve(target).Execute();
            var step = Assert.IsType<MoveCommand>(IoC.Resolve<ICommand>("Commands.Move", target));
            if (y == int.MaxValue) Assert.Throws<OverflowException>(step.Execute);
            else step.Execute();
        }
        Assert.Equal(y == int.MaxValue ? initial : new Point(12, 8), vector.Object.Position);
        Assert.Equal(vector.Object.Position, scalar.Position);
    }

    private sealed class ScalarRole(Point start, int speed) : IMoving
    {
        public Point Position { get; set; } = start;
        public Angle Direction { get; set; } = new Angle(0);
        public Vector Velocity => new((int)Math.Round(speed * Math.Cos(Direction)),
            (int)Math.Round(speed * Math.Sin(Direction)));
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}
