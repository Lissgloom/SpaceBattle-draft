using SpaceBattle.Lib.Negotiation.Validation;
using Xunit;
using SpaceBattle.Lib.Negotiation;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Versioning;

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

                var command = IoC.Resolve<ICommand>("Rules.Commands.ParseRules", new RuleParseTask("", new RuleTextParser(new RuleCatalog(1, []))));
                Assert.NotNull(command);
                foreach (var args in new object[][] { [], [null!], [new object()], [new object(), new object()] })
                    Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Rules.Commands.ParseRules", args));
                var validationTask = new RuleValidationTask(new RuleSetBuilder().Build(1), new CompositeRuleValidator([]));
                var validate = IoC.Resolve<ICommand>("Rules.Commands.ValidateRules", validationTask);
                Assert.IsType<ValidateRulesCommand>(validate);
                validate.Execute();
                Assert.True(validationTask.Result!.IsValid);
                var manager = new RuleVersionManager(new RuleSetBuilder().Build(1), new CompositeRuleValidator([]));
                var confirm = IoC.Resolve<ICommand>("Rules.Commands.ConfirmRules", new RuleConfirmationContext(manager));
                Assert.IsType<ConfirmRulesCommand>(confirm);
                confirm.Execute();
                Assert.True(manager.Current.IsConfirmed);
            }
        }

        [Fact]
        public void InvalidOrAmbiguousBatchesAreRejectedBeforeRegistration()
        {
            using var scope = new IocFixture();
            Assert.Throws<ArgumentNullException>(() => CommandRegistrar.RegisterTypes(null!));
            foreach (var type in new[] { typeof(NotACommand), typeof(AbstractCommand), typeof(ValueCommand),
                typeof(ManyConstructorsCommand), typeof(NoArgumentsCommand), typeof(ConcreteArgumentCommand), typeof(IInterfaceCommand) })
                Assert.Throws<ArgumentException>(() => CommandRegistrar.RegisterTypes([type]));
            Assert.Throws<ArgumentException>(() => CommandRegistrar.RegisterTypes([typeof(ParseRulesCommand), typeof(ParseRulesCommand)]));
            Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Rules.Commands.ParseRules"));
            CommandRegistrar.RegisterTypes([typeof(RuleSet)]);
        }

        private sealed class NotACommand;
        private abstract class AbstractCommand : ICommand { public abstract void Execute(); }
        private struct ValueCommand : ICommand { public void Execute() { } }
        private interface IInterfaceCommand : ICommand;
        private sealed class ManyConstructorsCommand : ICommand
        {
            public ManyConstructorsCommand() { }
            public ManyConstructorsCommand(IRuleParseTask task) { }
            public void Execute() { }
        }
        private sealed class NoArgumentsCommand : ICommand
        {
            public NoArgumentsCommand() { }
            public void Execute() { }
        }
        private sealed class ConcreteArgumentCommand : ICommand
        {
            public ConcreteArgumentCommand(RuleSet rules) { }
            public void Execute() { }
        }
    }
}
