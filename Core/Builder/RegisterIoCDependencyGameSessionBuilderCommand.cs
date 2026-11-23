namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyGameSessionBuilderCommand : ICommand
{
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "GameBuilder.Commands.Macro", (object[] args) => new MacroCommand((IEnumerable<ICommand>)args[0])).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.Context.Create", (object[] args) => new GameSessionContext((GameSessionBlueprint)args[0])).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Create", (object[] args) => new InMemorySessionEntityStore()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Items.Create", (object[] args) => new GameItem(((IReadOnlyDictionary<string, object>)args[0]).ToDictionary(kv => kv.Key, kv => kv.Value))).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.Scope.Create", (object[] args) => new CreateSessionScopeBuildCommand(new SessionScopeStageFactory((IGameSessionContext)args[0]))).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.Build.InitStorage", (object[] args) => new InitializeSessionStorageBuildCommand(new SessionStorageStageFactory((IGameSessionContext)args[0]))).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.Build.PopulateEntities", (object[] args) => new PopulateSessionEntitiesBuildCommand(new SessionEntitiesStageFactory((IGameSessionContext)args[0]))).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Session.Builder.Default", (object[] args) => new CommandDrivenGameSessionBuilder().AddStep("Game.Session.Build.InitStorage").AddStep("Game.Session.Build.PopulateEntities")).Execute();
    }

}
