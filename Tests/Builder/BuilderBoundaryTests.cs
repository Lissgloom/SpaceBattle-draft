using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class BuilderBoundaryTests : IocFixture
{
    [Fact] public void MissingQueueRestoresScope() { new RegisterIoCDependencyGameSessionBuilderCommand(Ioc).Execute(); var scope = Ioc.Resolve<object>("IoC.Scope.Current"); var builder = Ioc.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default"); Assert.Throws<KeyNotFoundException>(() => builder.Build(new("id", [], new Dictionary<string, string[]>(), 10))); Assert.Same(scope, Ioc.Resolve<object>("IoC.Scope.Current")); }
    [Fact] public void EmptyIdAndInvalidFrameFail() { Assert.Throws<ArgumentException>(() => new GameSessionContext(new("", [], new Dictionary<string, string[]>(), 10))); Assert.Throws<ArgumentOutOfRangeException>(() => new CommandDrivenGameSessionBuilder(Ioc).Build(new("id", [], new Dictionary<string, string[]>(), 0))); }
}
