namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class ConfirmRulesCommand : ICommand
{
    private readonly IRuleConfirmation _context;
    public ConfirmRulesCommand(IRuleConfirmation context) =>
        _context = context ?? throw new ArgumentNullException(nameof(context));
    public void Execute() => _context.Confirm(_context.ExpectedVersion);
}
