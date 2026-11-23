using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CreateMacroCommandStrategyTests : IocFixture
{
    public CreateMacroCommandStrategyTests()
    {
        new RegisterIoCDependencyMacroCommand().Execute();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrow_WhenSpecIsEmptyOrWhitespace(string spec)
    {
        Assert.Throws<ArgumentException>(() => new CreateMacroCommandStrategy(spec));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenSpecIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CreateMacroCommandStrategy(null!));
    }

    [Fact]
    public void Resolve_ReturnsMacroCommand_WhenSpecIsEmpty()
    {
        var target = new Mock<IGameItem>().Object;
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Specs.Test", (object[] _) => Array.Empty<string>()).Execute();

        var strategy = new CreateMacroCommandStrategy("Specs.Test");
        var macro = strategy.Resolve(target);

        Assert.IsType<MacroCommand>(macro);
    }

    [Fact]
    public void Resolve_ExecutesAllCommandsInConfiguredOrder()
    {
        var target = new Mock<IGameItem>().Object;
        var order = new List<string>();
        var cmd1 = new Mock<SpaceBattle.Lib.ICommand>();
        var cmd2 = new Mock<SpaceBattle.Lib.ICommand>();
        cmd1.Setup(c => c.Execute()).Callback(() => order.Add("C1"));
        cmd2.Setup(c => c.Execute()).Callback(() => order.Add("C2"));

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Specs.Test", (object[] _) => new[] { "C1", "C2" }).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "C1", (object[] _) => cmd1.Object).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "C2", (object[] _) => cmd2.Object).Execute();

        var strategy = new CreateMacroCommandStrategy("Specs.Test");
        strategy.Resolve(target).Execute();

        Assert.Equal(["C1", "C2"], order);
    }

    [Fact]
    public void Resolve_ShouldThrow_WhenArgsMissingOrTargetNull()
    {
        var strategy = new CreateMacroCommandStrategy("Specs.Test");

        Assert.Throws<ArgumentException>(() => strategy.Resolve());
        Assert.Throws<ArgumentException>(() => strategy.Resolve((object)null!));
    }

    [Fact]
    public void Resolve_ShouldThrow_WhenSpecOrInnerCommandMissing()
    {
        var target = new Mock<IGameItem>().Object;

        Assert.ThrowsAny<Exception>(() => new CreateMacroCommandStrategy("Specs.Missing").Resolve(target));

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Specs.Broken", (object[] _) => new[] { "Commands.Unknown" }).Execute();
        Assert.ThrowsAny<Exception>(() => new CreateMacroCommandStrategy("Specs.Broken").Resolve(target));
    }
}
