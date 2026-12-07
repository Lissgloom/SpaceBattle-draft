using SpaceBattle.Lib.Negotiation.Validation;
using Xunit;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Versioning;

namespace SpaceBattle.Tests.Negotiation
{
    public class RulesVersioningTests
    {
        [Fact]
        public void StartAdmissionRequiresCurrentConfirmedRevision()
        {
            using var scope = new IocFixture();
            new RulesSchemaModule([]).Register();
            new RulesValidationModule([]).Register();
            new RuleVersioningModule().Register();
            Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleStartAdmission>("Rules.Versioning.StartAdmission"));
            var schema = new RuleSetBuilder().Build(1);
            var manager = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", schema);
            var admission = IoC.Resolve<IRuleStartAdmission>("Rules.Versioning.StartAdmission");
            Assert.Throws<InvalidOperationException>(() => admission.RequireConfirmed(1));
            manager.Confirm(1);
            Assert.Same(manager.Current, admission.RequireConfirmed(1));
            manager.UpdateSchema(schema);
            Assert.Throws<InvalidOperationException>(() => admission.RequireConfirmed(1));
            Assert.Throws<InvalidOperationException>(() => admission.RequireConfirmed(2));
            manager.Confirm(2);
            Assert.Throws<InvalidOperationException>(() => admission.RequireConfirmed(1));
            Assert.Same(manager.Current, admission.RequireConfirmed(2));
        }

        [Fact]
        public void Manager_StartsAtVersion1_NotConfirmed()
        {
            var schema = new RuleSetBuilder().Build(1);
            var manager = new RuleVersionManager(schema, new CompositeRuleValidator([]));

            Assert.Equal(1, manager.Current.Version);
            Assert.False(manager.Current.IsConfirmed);
        }

        [Fact]
        public void Manager_IncrementsVersion_AndResetsConfirmation()
        {
            var schema = new RuleSetBuilder().Build(1);
            var manager = new RuleVersionManager(schema, new CompositeRuleValidator([]));

            manager.Confirm(manager.Current.Version);
            Assert.True(manager.Current.IsConfirmed);

            var newSchema = new RuleSetBuilder().Build(1);
            manager.UpdateSchema(newSchema);

            Assert.Equal(2, manager.Current.Version);
            Assert.False(manager.Current.IsConfirmed);
        }

        [Fact]
        public void Module_RegistersManagerInIoC()
        {
            using (new IocFixture())
            {
                new RulesSchemaModule([]).Register();
                new RulesValidationModule([]).Register();
                new RuleVersioningModule().Register();
                var schema = new RuleSetBuilder().Build(1);

                var manager = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", schema);

                Assert.NotNull(manager);
                Assert.Equal(1, manager.Current.Version);
            }
        }

        [Fact]
        public void RuleVersion_SchemaProperty_IsAccessible()
        {
            var schema = new RuleSetBuilder().Build(1);
            var version = new RuleVersion(schema);

            Assert.NotNull(version.Schema);
            Assert.Same(schema, version.Schema);
        }

        [Fact]
        public void RuleVersioningModule_ConfirmCommand_CanBeResolvedAndExecuted()
        {
            using var scope = new IocFixture();
            var module = new RuleVersioningModule();
            new RulesSchemaModule([]).Register();
            new RulesValidationModule([]).Register();
            module.Register();

            var schema = new RuleSetBuilder().Build(1);

            var manager = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", schema);
            var confirmCmd = IoC.Resolve<ICommand>("Rules.Versioning.Confirm", schema);
            Assert.NotNull(confirmCmd);

            Assert.False(manager.Current.IsConfirmed);
            confirmCmd.Execute();
            Assert.True(manager.Current.IsConfirmed);
        }
    }
}
