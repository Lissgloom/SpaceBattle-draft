using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class BuilderBoundaryTests : IocFixture
{
    [Fact] public void MissingQueueRestoresScope() { new RegisterIoCDependencyGameSessionBuilderCommand().Execute(); var scope = IoC.Resolve<object>("Scopes.Current"); var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default"); Assert.Throws<KeyNotFoundException>(() => builder.Build(new("id", [], new Dictionary<string, string[]>(), 10))); Assert.Same(scope, IoC.Resolve<object>("Scopes.Current")); }
    [Fact] public void EmptyIdAndInvalidFrameFail() { Assert.Throws<ArgumentException>(() => new GameSessionContext(new("", [], new Dictionary<string, string[]>(), 10))); Assert.Throws<ArgumentOutOfRangeException>(() => new CommandDrivenGameSessionBuilder().Build(new("id", [], new Dictionary<string, string[]>(), 0))); }
}
