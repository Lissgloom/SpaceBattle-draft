using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class BuilderBoundaryTests : IocFixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DepthLimitIncludesAlreadyValidatedSubtrees(bool leavesFirst)
    {
        GameSessionBlueprint Chain(int count)
        {
            var keys = Enumerable.Range(1, count);
            var specs = (leavesFirst ? keys.Reverse() : keys).ToDictionary(i => $"Specs.{i}",
                i => i < count ? new[] { $"Macro.{i + 1}" } : ["Move", "Move"]);
            return new GameSessionBlueprint("id", [], specs, 10);
        }
        Assert.Equal(64, Chain(64).MacroSpecs.Count);
        Assert.Throws<ArgumentException>(() => Chain(65));
    }

    [Theory]
    [InlineData("IoC.Register")][InlineData("Scopes.New")][InlineData("Engine.Loop.Container")]
    [InlineData("GameBuilder.Repository")][InlineData("Commands.Move")][InlineData("Specs.")]
    public void RejectsReservedOrEmptySpec(string key) => Assert.Throws<ArgumentException>(() =>
        new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { [key] = ["Move"] }, 10));

    [Fact]
    public void RejectsNullComponents()
    {
        var empty = new Dictionary<string, string[]>();
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", null!, empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [], null!, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [null!], empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [new("e", null!)], empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [new("e", new Dictionary<string, object> { ["p"] = null! })], empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { ["Specs.Move"] = null! }, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { ["Specs.Move"] = [null!] }, 10));
    }

    [Theory]
    [InlineData("Move", "Move")]
    [InlineData("Move", "Rotate", "Move")]
    public void RepeatedLeavesExecuteInOrder(params string[] steps)
    {
        var plan = new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { ["Specs.A"] = steps }, 10);
        var calls = new List<string>();
        foreach (var step in steps.Distinct())
            IoC.Resolve<ICommand>("IoC.Register", step, _ => new ActionCommand(() => calls.Add(step))).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Specs.A", _ => plan.MacroSpecs["Specs.A"].ToArray()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.Macro", args => new MacroCommand((ICommand[])args[0])).Execute();
        new CreateMacroCommandStrategy("Specs.A").Resolve(new GameItem()).Execute();
        Assert.Equal(steps, calls);
    }

    [Fact]
    public void CompletedAndExternalMacrosMayBeReferencedAgain()
    {
        var plan = new GameSessionBlueprint("id", [], new Dictionary<string, string[]>
        {
            ["Specs.A"] = ["Macro.B", "Macro.B"], ["Specs.B"] = ["Macro.External"]
        }, 10);
        Assert.Equal(2, plan.MacroSpecs["Specs.A"].Count);
    }

    [Theory]
    [InlineData("Macro.A")]
    [InlineData("Macro.B")]
    public void RejectsRecursiveSpecs(string next)
    {
        Assert.Throws<ArgumentException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]>
        {
            ["Specs.A"] = [next], ["Specs.B"] = ["Macro.A"]
        }, 10));
    }

    [Theory]
    [InlineData(false)][InlineData(true)]
    public void MissingStorageCannotProduceResult(bool withRepository)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Test.Builder.Partial", args => new ActionCommand(() =>
        {
            if (withRepository) ((IGameSessionContext)args[0]).Repository = new InMemorySessionEntityStore();
        })).Execute();
        Assert.Throws<InvalidOperationException>(() => new CommandDrivenGameSessionBuilder().AddStep("Test.Builder.Partial")
            .Build(new("id", [], new Dictionary<string, string[]>(), 10)));
    }
    [Fact] public void MissingQueueRestoresScope() { new RegisterIoCDependencyGameSessionBuilderCommand().Execute(); var scope = IoC.Resolve<object>("Scopes.Current"); var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default"); Assert.Throws<KeyNotFoundException>(() => builder.Build(new("id", [], new Dictionary<string, string[]>(), 10))); Assert.Same(scope, IoC.Resolve<object>("Scopes.Current")); }
    [Fact] public void EmptyIdAndInvalidFrameFail() { Assert.Throws<ArgumentException>(() => new GameSessionBlueprint("", [], new Dictionary<string, string[]>(), 10)); Assert.Throws<ArgumentOutOfRangeException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]>(), 0)); }
}
