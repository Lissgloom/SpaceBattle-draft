namespace SpaceBattle.Lib;

public sealed class CommandDrivenGameSessionBuilder : IGameSessionBuilder
{
    private readonly List<string> _steps = [];
    public IGameSessionBuilder AddStep(string stepCommandKey) { ArgumentException.ThrowIfNullOrWhiteSpace(stepCommandKey); _steps.Add(stepCommandKey); return this; }
    public IGameSessionContext Build(GameSessionBlueprint blueprint)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        if (blueprint.FrameLimit <= 0) throw new ArgumentOutOfRangeException(nameof(blueprint));
        var context = IoC.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        IoC.Resolve<ICommand>("Game.Session.Scope.Create", context).Execute();
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            var commands = _steps.Select(key => IoC.Resolve<ICommand>(key, context)).ToArray();
            IoC.Resolve<ICommand>("GameBuilder.Commands.Macro", (object)commands).Execute();
        }), context.Scope).Execute();
        return context;
    }
}
