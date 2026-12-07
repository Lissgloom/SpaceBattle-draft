using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class RuleAgreementTests : IocFixture
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void QuorumIsPerRevisionAndDuplicateVotesDoNotCount(int size)
    {
        var schema = new RuleSetBuilder().Build(1);
        var ids = Enumerable.Range(0, size).Select(i => $"peer-{i}").ToArray();
        var agreement = new MultiPartyRuleAgreement(schema, new CompositeRuleValidator([]), ids);
        Assert.False(agreement.ConfirmByParticipant(ids[0], 1));
        Assert.False(agreement.ConfirmByParticipant(ids[0], 1));
        agreement.UpdateSchema(schema);
        Assert.Throws<ArgumentException>(() => agreement.ConfirmByParticipant("unknown", 2));
        Assert.Throws<InvalidOperationException>(() => agreement.ConfirmByParticipant(ids[0], 1));
        Parallel.ForEach(ids.Skip(1), id => Assert.False(agreement.ConfirmByParticipant(id, 2)));
        Assert.True(agreement.ConfirmByParticipant(ids[0], 2));
        Assert.True(agreement.ConfirmByParticipant(ids[0], 2));
        Assert.Same(schema, agreement.RequireConfirmed(2).Schema);
        Assert.True(agreement.Current.IsConfirmed);
    }

    [Fact]
    public void InvalidParticipantListsAreRejected()
    {
        var schema = new RuleSetBuilder().Build(1);
        var validator = new CompositeRuleValidator([]);
        Assert.Throws<ArgumentNullException>(() => new MultiPartyRuleAgreement(schema, validator, null!));
        Assert.Throws<ArgumentNullException>(() => new MultiPartyRuleAgreement(schema, validator, [null!]));
        Assert.Throws<ArgumentException>(() => new MultiPartyRuleAgreement(schema, validator, []));
        Assert.Throws<ArgumentException>(() => new MultiPartyRuleAgreement(schema, validator, [" "]));
        Assert.Throws<ArgumentException>(() => new MultiPartyRuleAgreement(schema, validator, ["peer", "peer"]));
    }

    [Fact]
    public void ParallelUpdatesAndConfirmationsNeverConfirmAnUnrequestedRevision()
    {
        var schema = new RuleSetBuilder().Build(1);
        var manager = new RuleVersionManager(schema, new CompositeRuleValidator([]));
        Parallel.Invoke(() => Parallel.For(0, 128, _ => manager.UpdateSchema(schema)),
            () => Parallel.For(0, 128, _ =>
            {
                try { manager.Confirm(1); }
                catch (InvalidOperationException) { Assert.True(manager.Current.Version > 1); }
            }));
        Assert.Equal(129, manager.Current.Version);
        Assert.False(manager.Current.IsConfirmed);
    }

    [Fact]
    public void ActivationRequiresAdmissionAndPublishesOnlyInCapturedGameScope()
    {
        ArchitectureContractAssert.GameCommand<ApplyConfirmedRulesCommand>();
        Assert.Throws<ArgumentNullException>(() => new ApplyConfirmedRulesCommand(null!));
        new RuleVersioningModule().Register();
        var first = IoC.Resolve<Scope>("Scopes.New");
        var second = IoC.Resolve<Scope>("Scopes.New");
        Activate(first, new RuleSetBuilder().Build(1));
        Activate(second, new RuleSetBuilder().Build(2));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<RuleSet>("Rules.Active.Set"));
        new InSeparateScopeCommand(new ActionCommand(() => Assert.Equal(1, IoC.Resolve<RuleSet>("Rules.Active.Set").SchemaVersion)), first).Execute();

        static void Activate(Scope scope, RuleSet schema)
        {
            var agreement = new MultiPartyRuleAgreement(schema, new CompositeRuleValidator([]), ["one", "two"]);
            new InSeparateScopeCommand(new ActionCommand(() =>
            {
                var apply = IoC.Resolve<ICommand>("Rules.Versioning.Apply", agreement, 1);
                Assert.Throws<InvalidOperationException>(apply.Execute);
                Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<RuleSet>("Rules.Active.Set"));
                agreement.ConfirmByParticipant("one", 1);
                agreement.ConfirmByParticipant("two", 1);
                apply.Execute();
                Assert.Same(schema, IoC.Resolve<RuleSet>("Rules.Active.Set"));
                var view = IoC.Resolve<IReadOnlyGameItem>("Rules.Active.Adapter");
                Assert.Equal(schema.SchemaVersion, view.GetProperty("SchemaVersion"));
                Assert.IsNotAssignableFrom<IGameItem>(view);
            }), scope).Execute();
        }
    }
}