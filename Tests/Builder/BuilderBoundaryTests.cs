using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class BuilderBoundaryTests : IocFixture
{
    [Theory]
    [InlineData("IoC.Register")][InlineData("Scopes.New")][InlineData("Engine.Loop.Container")]
    [InlineData("GameBuilder.Repository")][InlineData("Commands.Move")][InlineData("Specs.")]
    public void RejectsReservedOrEmptySpec(string key) => Assert.Throws<ArgumentException>(() =>
        new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { [key] = ["Move"] }, 10));

    [Fact]
    public void RejectsNullComponentsAndDuplicateSteps()
    {
        var empty = new Dictionary<string, string[]>();
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", null!, empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [], null!, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [null!], empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [new("e", null!)], empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [new("e", new Dictionary<string, object> { ["p"] = null! })], empty, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { ["Specs.Move"] = null! }, 10));
        Assert.Throws<ArgumentNullException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { ["Specs.Move"] = [null!] }, 10));
        Assert.Throws<ArgumentException>(() => new GameSessionBlueprint("id", [], new Dictionary<string, string[]> { ["Specs.Move"] = ["Move", "Move"] }, 10));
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
