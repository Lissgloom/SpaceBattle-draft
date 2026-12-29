namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyGameSessionBuilderCommand : ICommand
{
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["GameBuilder.BatchWriter"] = Factory(() => new DirectSessionEntityBatchWriter()),
            ["GameBuilder.Commands.Macro"] = Factory((IEnumerable<ICommand> commands) => new MacroCommand(commands)),
            ["Game.Session.Context.Create"] = Factory((GameSessionBlueprint blueprint) => new GameSessionContext(blueprint)),
            ["Game.Repository.Create"] = Factory(() => new InMemorySessionEntityStore()),
            ["Game.Items.Create"] = Factory((IReadOnlyDictionary<string, object> properties) => new GameItem(properties.ToDictionary(kv => kv.Key, kv => kv.Value))),
            ["Game.Session.Scope.Create"] = Factory((IGameSessionContext context) => new CreateSessionScopeBuildCommand(new SessionScopeStageFactory(context))),
            ["Game.Session.Build.InitStorage"] = Factory((IGameSessionContext context) => new InitializeSessionStorageBuildCommand(new SessionStorageStageFactory(context))),
            ["Game.Session.Build.PopulateEntities"] = Factory((IGameSessionContext context) => new PopulateSessionEntitiesBuildCommand(new SessionEntitiesStageFactory(context))),
            ["Game.Session.Builder.Default"] = Factory(() => new CommandDrivenGameSessionBuilder()
                .AddStep("Game.Session.Build.InitStorage").AddStep("Game.Session.Build.PopulateEntities"))
        }).Execute();
    }

    internal static Func<object[], object> Factory(Func<object> create) => args => args.Length == 0
        ? create()
        : throw new ArgumentException("Expected no arguments.", nameof(args));

    internal static Func<object[], object> Factory<T>(Func<T, object> create) => args => args is [T value]
        ? create(value)
        : throw new ArgumentException($"Expected exactly one non-null {typeof(T).Name} argument.", nameof(args));
}
