namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyGameSessionBuilderCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyGameSessionBuilderCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Macro", (object[] args) => new MacroCommand((IEnumerable<ICommand>)args[0])).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Session.Context.Create", (object[] args) => new GameSessionContext((GameSessionBlueprint)args[0])).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Repository.Create", (object[] args) => new InMemoryGameRepository()).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Items.Create", (object[] args) => new GameItem(((IReadOnlyDictionary<string, object>)args[0]).ToDictionary(kv => kv.Key, kv => kv.Value))).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Session.Scope.Create", (object[] args) => new CreateSessionScopeBuildCommand(new SessionBuildStepFactory(Ioc, (IGameSessionContext)args[0]))).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Session.Build.InitStorage", (object[] args) => new InitializeSessionStorageBuildCommand(new SessionBuildStepFactory(Ioc, (IGameSessionContext)args[0]))).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Session.Build.PopulateEntities", (object[] args) => new PopulateSessionEntitiesBuildCommand(new SessionBuildStepFactory(Ioc, (IGameSessionContext)args[0]))).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Session.Builder.Default", (object[] args) => new CommandDrivenGameSessionBuilder(Ioc).AddStep("Game.Session.Build.InitStorage").AddStep("Game.Session.Build.PopulateEntities")).Execute();
    }

}
