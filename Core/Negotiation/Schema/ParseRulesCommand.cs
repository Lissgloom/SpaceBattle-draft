using SpaceBattle.Lib;

namespace SpaceBattle.Lib.Negotiation.Schema;

public sealed class ParseRulesCommand : ICommand
{
    private readonly IRuleParseTask _task;

    public ParseRulesCommand(IRuleParseTask task) => _task = task ?? throw new ArgumentNullException(nameof(task));

    public void Execute() => _task.SetResult(_task.Parser.Parse(_task.Text));
}


