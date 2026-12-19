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
        Assert.Throws<ArgumentNullException>(() => strategy.Resolve(null!));
    }

    [Fact]
    public void ResolveRejectsExtraArgumentsWithoutInvokingFactories()
    {
        Register("Specs.Test", _ => throw new InvalidOperationException("Specification must not be resolved."));
        Register("Commands.Step", _ => throw new InvalidOperationException("Step must not be built."));
        Assert.Throws<ArgumentException>(() => new CreateMacroCommandStrategy("Specs.Test").Resolve(new object(), new object()));
    }

    [Fact]
    public void Resolve_ShouldThrow_WhenSpecOrInnerCommandMissing()
    {
        var target = new Mock<IGameItem>().Object;

        Assert.Contains("Specs.Missing", Assert.Throws<KeyNotFoundException>(() => new CreateMacroCommandStrategy("Specs.Missing").Resolve(target)).Message);

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Specs.Broken", (object[] _) => new[] { "Commands.Unknown" }).Execute();
        Assert.Contains("Commands.Unknown", Assert.Throws<KeyNotFoundException>(() => new CreateMacroCommandStrategy("Specs.Broken").Resolve(target)).Message);
    }

    [Theory]
    [InlineData(false, "Specs.A -> Specs.A")]
    [InlineData(true, "Specs.A -> Specs.B -> Specs.A")]
    public void RejectsCyclesAndRecoversForRepeatedLeaf(bool mutual, string path)
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        var a = new CreateMacroCommandStrategy("Specs.A");
        Register("Macro.A", a.Resolve);
        Register("Macro.B", new CreateMacroCommandStrategy("Specs.B").Resolve);
        Register("Specs.A", _ => new[] { mutual ? "Macro.B" : "Macro.A" });
        Register("Specs.B", _ => new[] { "Macro.A" });
        Assert.Contains(path, Assert.Throws<InvalidOperationException>(() => a.Resolve(new object())).Message);
        Assert.Same(scope, IoC.Resolve<Scope>("Scopes.Current"));

        var executions = 0;
        Register("Specs.A", _ => new[] { "Commands.Leaf", "Commands.Leaf" });
        Register("Commands.Leaf", _ => new ActionCommand(() => executions++));
        a.Resolve(new object()).Execute();
        Assert.Equal(2, executions);
    }

    [Fact]
    public void RejectsExcessiveDepthAndPreservesFactoryErrorIdentity()
    {
        for (var i = 0; i < 65; i++)
        {
            var index = i;
            Register($"Macro.{index}", new CreateMacroCommandStrategy($"Specs.{index}").Resolve);
            Register($"Specs.{index}", _ => new[] { $"Macro.{index + 1}" });
        }
        var error = Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Macro.0", new object()));
        Assert.Contains("depth", error.Message);
        Assert.Contains("Specs.63 -> Specs.64", error.Message);

        var original = new NotSupportedException();
        Register("Specs.0", _ => throw original);
        Assert.Same(original, Assert.Throws<NotSupportedException>(() => IoC.Resolve<ICommand>("Macro.0", new object())));
    }

    [Fact]
    public void CapturedSnapshotCanBuildAgainAfterFactoryFailure()
    {
        Scope? captured = null;
        var attempts = 0;
        var strategy = new CreateMacroCommandStrategy("Specs.Retry");
        Register("Specs.Retry", _ =>
        {
            captured = IoC.Resolve<Scope>("Scopes.Current");
            if (++attempts == 1) throw new InvalidOperationException();
            return Array.Empty<string>();
        });
        Assert.Throws<InvalidOperationException>(() => strategy.Resolve(new object()));
        var previous = IoC.Resolve<Scope>("Scopes.Current");
        new InSeparateScopeCommand(new ActionCommand(() => strategy.Resolve(new object())), captured!).Execute();
        Assert.Equal(2, attempts);
        Assert.Same(previous, IoC.Resolve<Scope>("Scopes.Current"));
    }

    private static void Register(string key, Func<object[], object> strategy) =>
        IoC.Resolve<ICommand>("IoC.Register", key, strategy).Execute();
}
