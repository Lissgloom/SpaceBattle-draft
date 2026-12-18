using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RotationIntegrationTests : IocFixture
{
    [Fact]
    public void HostConvertsQuarterTurnsToEighthsBeforeCreatingCommand()
    {
        var role = new Mock<IRotating>();
        var velocity = new Angle(1, 4);
        role.SetupProperty(x => x.Angle, new Angle(1, 8));
        role.SetupGet(x => x.AngularVelocity).Returns(velocity);
        Assert.Throws<ArgumentException>(() => new RotateCommand(role.Object).Execute());
        role.VerifySet(x => x.Angle = It.IsAny<Angle>(), Times.Never());
        role.SetupGet(x => x.AngularVelocity).Returns(new Angle(velocity.Numerator * 2, 8));
        new RotateCommand(role.Object).Execute();
        Assert.Equal(new Angle(3, 8), role.Object.Angle);
    }

    [Theory]
    [InlineData("Commands.Rotate")]
    [InlineData("Macro.Rotate")]
    public void RotatesDictionaryThroughPropertyStrategies(string command)
    {
        IGameItem item = new GameItem(new Dictionary<string, object>
        {
            ["Direction"] = new Angle(7), ["AngularVelocity"] = new Angle(2)
        });
        Register("Properties.Direction", a => ((IGameItem)a[0]).GetProperty("Direction"));
        Register("Properties.AngularVelocity", a => ((IGameItem)a[0]).GetProperty("AngularVelocity"));
        Register("Properties.Direction.Set", a => new ActionCommand(() => ((IGameItem)a[0]).SetProperty("Direction", a[1])));
        Register("Adapters.IRotating", a => new PropertyRole((IGameItem)a[0]));
        Register("Specs.Rotate", _ => new[] { "Commands.Rotate" });
        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterIoCDependencyRotateCommand().Execute();
        new RegisterIoCDependencyMacroRotateCommand().Execute();
        IoC.Resolve<ICommand>(command, item).Execute();
        Assert.Equal(new Angle(1), item.GetProperty("Direction"));
    }

    private sealed class PropertyRole(IGameItem item) : IRotating
    {
        public Angle Angle
        {
            get => IoC.Resolve<Angle>("Properties.Direction", item);
            set => IoC.Resolve<ICommand>("Properties.Direction.Set", item, value).Execute();
        }
        public Angle AngularVelocity => IoC.Resolve<Angle>("Properties.AngularVelocity", item);
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}
