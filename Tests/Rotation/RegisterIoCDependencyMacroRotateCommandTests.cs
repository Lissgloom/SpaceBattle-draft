using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyMacroRotateCommandTests : IocFixture
{
    [Fact]
    public void MacroResolvesSpecifiedRotationForTheOriginalTarget()
    {
        var target = new object();
        var rotating = new Mock<IRotating>();
        rotating.SetupProperty(role => role.Angle, new Angle(1, 8));
        rotating.SetupGet(role => role.AngularVelocity).Returns(new Angle(1, 8));
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IRotating", args =>
        {
            Assert.Same(target, Assert.Single(args));
            return rotating.Object;
        }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Specs.Rotate", _ => new[] { "Commands.Rotate" }).Execute();
        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterIoCDependencyRotateCommand().Execute();
        new RegisterIoCDependencyMacroRotateCommand().Execute();

        var macro = IoC.Resolve<ICommand>("Macro.Rotate", target);
        Assert.Equal(new Angle(1, 8), rotating.Object.Angle);
        macro.Execute();
        Assert.Equal(new Angle(2, 8), rotating.Object.Angle);
    }

    [Fact]
    public void MacroResolutionFailsWithoutSpecification()
    {
        new RegisterIoCDependencyMacroRotateCommand().Execute();

        var error = Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Macro.Rotate", new object()));
        Assert.Contains("Specs.Rotate", error.Message);
    }
}
