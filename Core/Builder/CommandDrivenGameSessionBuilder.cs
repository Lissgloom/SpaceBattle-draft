namespace SpaceBattle.Lib;

public sealed class CommandDrivenGameSessionBuilder : IGameSessionBuilder
{
    private readonly IIoc _ioc;
    private readonly List<string> _steps = [];
    public CommandDrivenGameSessionBuilder(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); _ioc = ioc; }
    public IGameSessionBuilder AddStep(string stepCommandKey) { ArgumentException.ThrowIfNullOrWhiteSpace(stepCommandKey); _steps.Add(stepCommandKey); return this; }
    public IGameSessionContext Build(GameSessionBlueprint blueprint)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        if (blueprint.FrameLimit <= 0) throw new ArgumentOutOfRangeException(nameof(blueprint));
        var context = _ioc.Resolve<IGameSessionContext>("Game.Session.Context.Create", blueprint);
        _ioc.Resolve<ICommand>("Game.Session.Scope.Create", context).Execute();
        var commands = _steps.Select(key => _ioc.Resolve<ICommand>(key, context)).ToArray();
        var macro = _ioc.Resolve<ICommand>("Commands.Macro", (object)commands);
        new InSeparateScopeCommand(macro, context.Scope, _ioc).Execute();
        return context;
    }
}
