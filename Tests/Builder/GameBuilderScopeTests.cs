using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class GameBuilderScopeTests : IocFixture
{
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
        var session = new CommandDrivenGameSessionBuilder().AddStep("Tests.Builder.Step")
            .Build(new("session", [], new Dictionary<string, string[]>(), 10));
        Assert.NotSame(parent, factoryScope);
        Assert.Same(factoryScope, executionScope);
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.IsType<MacroCommand>(original);
        Assert.IsType<MacroCommand>(IoC.Resolve<ICommand>("Commands.Macro", new EmptyCommand(), new EmptyCommand()));
        Assert.Same(session.Scope, executionScope);
    }
}