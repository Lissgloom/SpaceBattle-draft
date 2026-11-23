using Xunit;
using SpaceBattle.Lib.Negotiation;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib;

namespace SpaceBattle.Tests.Negotiation
{
    public class CommandRegistrarTests
    {
        [Fact]
        public void RegisterCommands_RegistersAllICommandImplementations()
        {
            using (new IocFixture())
            {
                var assembly = typeof(ParseRulesCommand).Assembly;
                CommandRegistrar.RegisterCommands(assembly);
                
                // Проверяем, что команда зарегистрировалась (ParseRulesCommand)
                var command = IoC.Resolve<ICommand>("Rules.Commands.ParseRules", new RuleParseTask("", new RuleTextParser(new RuleCatalog(1, []))));
                Assert.NotNull(command);
            }
        }
    }
}


