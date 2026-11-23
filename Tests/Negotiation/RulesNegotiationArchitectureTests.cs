using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public class RulesNegotiationArchitectureTests
{
    [Fact]
    public void GameCommandsFollowCommonContract()
    {
        ArchitectureContractAssert.GameCommand<ParseRulesCommand>();
        ArchitectureContractAssert.GameCommand<ValidateRulesCommand>();
        ArchitectureContractAssert.GameCommand<ConfirmRulesCommand>();
    }
}