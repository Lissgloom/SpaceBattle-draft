using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class GameBuilderScopeTests : IocFixture
{
    [Fact]
    public void FrozenConfigurationRejectsRegistrationButSupportsBuildingBelowRedirectingAnchor()
    {
        var registration = new RegisterIoCDependencyGameSessionBuilderCommand();
        var configuration = IoC.Resolve<Scope>("Scopes.New");
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            registration.Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => new TestQueue()).Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object).Execute();
        }), configuration).Execute();
        var anchor = new RedirectingScope(configuration).Anchor;
        new InSeparateScopeCommand(new ActionCommand(() => Assert.Throws<InvalidOperationException>(registration.Execute)), configuration).Execute();
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
            var result = builder.Build(new("id", [], new Dictionary<string, string[]>(), 1));
            Assert.NotSame(anchor, result.Scope);
            Assert.Same(anchor, IoC.Resolve<Scope>("Scopes.Current"));
        }), anchor).Execute();
    }

    [Theory]
    [InlineData("GameBuilder.Commands.Macro", true)]
    [InlineData("Game.Session.Context.Create", true)]
    [InlineData("Game.Repository.Create", false)]
    [InlineData("Game.Items.Create", true)]
    [InlineData("Game.Session.Scope.Create", true)]
    [InlineData("Game.Session.Build.InitStorage", true)]
    [InlineData("Game.Session.Build.PopulateEntities", true)]
    [InlineData("Game.Session.Builder.Default", false)]
    public void RegistrationFactoriesRejectMalformedArguments(string key, bool requiresArgument)
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var invalid = requiresArgument ? new object[][] { [], [null!], [new object()], [new object(), new object()] } : [[new object()]];
        foreach (var args in invalid)
            Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<object>(key, args)).ParamName);
    }

    [Fact]
    public void PublishedEntityLookupRejectsInvalidIdAndOtherFactoriesRejectExtraArguments()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => new TestQueue()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object).Execute();
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        var session = builder.Build(new("id", [], new Dictionary<string, string[]> { ["Specs.Action"] = ["Commands.First"] }, 1));
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Same(session.Repository, IoC.Resolve<ISessionEntityStore>("GameBuilder.Repository"));
            Assert.Same(session.CommandQueue, IoC.Resolve<ICommandContainer>("Engine.Loop.Container"));
            Assert.NotNull(IoC.Resolve<ICommandReceiver>("Game.CommandsReceiver"));
            Assert.Equal("id", Assert.Throws<ArgumentException>(() => IoC.Resolve<IGameItem>("GameBuilder.Entity.Get", " ")).ParamName);
            Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("GameBuilder.Entity.Get")).ParamName);
            Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Specs.Action", 1)).ParamName);
        }), session.Scope).Execute();
    }
    [Fact]
    public void TwoLiveGamesKeepSeparateScopesQueuesEntitiesAndSpecs()
    {
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => new TestQueue()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object).Execute();
        var builder = IoC.Resolve<IGameSessionBuilder>("Game.Session.Builder.Default");
        var properties = new Dictionary<string, object> { ["hp"] = 10 };
        var entities = new[] { new GameEntityBlueprint("same", properties) };
        string[] steps = ["Commands.First"];
        var specs = new Dictionary<string, string[]> { ["Specs.Action"] = steps };
        var initial = new GameSessionBlueprint("one", entities, specs, 10);
        properties["hp"] = 20;
        steps[0] = "Commands.Second";
        var second = builder.Build(new("two", entities, specs, 20));
        entities[0] = new("other", properties);
        specs.Clear();
        var first = builder.Build(initial);

        Assert.Equal("one", first.SessionId);
        Assert.NotSame(first.Scope, second.Scope);
        Assert.NotSame(first.Repository, second.Repository);
        first.CommandQueue.Push(new ActionCommand(() =>
        {
            Assert.Equal("one", IoC.Resolve<string>("Game.Session.Id"));
            Assert.Equal(new[] { "Commands.First" }, IoC.Resolve<string[]>("Specs.Action"));
            var item = IoC.Resolve<IGameItem>("GameBuilder.Entity.Get", "same");
            Assert.Equal(10, item.GetProperty("hp"));
            item.SetProperty("hp", 1);
        }));
        Assert.Equal(0, second.CommandQueue.Size);
        second.CommandQueue.Push(new ActionCommand(() =>
        {
            Assert.Equal("two", IoC.Resolve<string>("Game.Session.Id"));
            Assert.Equal(new[] { "Commands.Second" }, IoC.Resolve<string[]>("Specs.Action"));
            Assert.Equal(20, IoC.Resolve<IGameItem>("GameBuilder.Entity.Get", "same").GetProperty("hp"));
        }));
        new InSeparateScopeCommand(first.CommandQueue.Pull(), first.Scope).Execute();
        new InSeparateScopeCommand(second.CommandQueue.Pull(), second.Scope).Execute();
    }

    private sealed class TestQueue : ICommandContainer
    {
        private readonly Queue<ICommand> _commands = new();
        public int Size => _commands.Count;
        public void Push(ICommand command) => _commands.Enqueue(command);
        public ICommand Pull() => _commands.Dequeue();
    }

    [Fact] public void StageFactoriesResolveInsideChildAndDoNotReplaceBaseMacro()
    {
        new RegisterIoCDependencyMacroCommand().Execute();
        var original = IoC.Resolve<ICommand>("Commands.Macro", (object)Array.Empty<ICommand>());
        new RegisterIoCDependencyGameSessionBuilderCommand().Execute();
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        Scope? factoryScope = null;
        Scope? executionScope = null;
        IoC.Resolve<ICommand>("IoC.Register", "Tests.Builder.Step", args => {
            factoryScope = IoC.Resolve<Scope>("Scopes.Current");
            Assert.Same(((IGameSessionContext)args[0]).Scope, factoryScope);
            return new ActionCommand(() => executionScope = IoC.Resolve<Scope>("Scopes.Current"));
        }).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.CreateCommandQueue", _ => new Mock<ICommandContainer>().Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.WrapReceiver", _ => new Mock<ICommandReceiver>().Object).Execute();
        var session = new CommandDrivenGameSessionBuilder().AddStep("Game.Session.Build.InitStorage").AddStep("Tests.Builder.Step")
            .Build(new("session", [], new Dictionary<string, string[]>(), 10));
        Assert.NotSame(parent, factoryScope);
        Assert.Same(factoryScope, executionScope);
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.IsType<MacroCommand>(original);
        Assert.IsType<MacroCommand>(IoC.Resolve<ICommand>("Commands.Macro", new EmptyCommand(), new EmptyCommand()));
        Assert.Same(session.Scope, executionScope);
    }
}