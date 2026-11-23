using SpaceBattle.Lib;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Команда разбора текста правил. Один параметр-интерфейс, внутри нет IoC.Resolve.
public sealed class ParseRulesCommand : ICommand
{
    private readonly IRuleParseTask _task;

    public ParseRulesCommand(IRuleParseTask task) => _task = task ?? throw new ArgumentNullException(nameof(task));

    public void Execute() => _task.SetResult(_task.Parser.Parse(_task.Text));
}


