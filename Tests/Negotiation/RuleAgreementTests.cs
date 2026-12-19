using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class RuleAgreementTests : IocFixture
{
    [Fact]
    public void ActivationRejectsUpdatesConfirmationAndNestedActivation()
    {
        var schema = new RuleSetBuilder().Build(1);
        var manager = new RuleVersionManager(schema, new CompositeRuleValidator([]));
        manager.Confirm(1);
        var confirmed = manager.Current;

        manager.WithConfirmed(1, version =>
        {
            Assert.Same(confirmed, version);
            Assert.Throws<InvalidOperationException>(() => manager.UpdateSchema(schema));
            Assert.Throws<InvalidOperationException>(() => manager.Confirm(1));
            Assert.Throws<InvalidOperationException>(() => manager.WithConfirmed(1, _ => { }));
            Assert.Same(confirmed, manager.RequireConfirmed(1));
        });

        Assert.Same(confirmed, manager.Current);
    }

    [Fact]
    public void FailedActivationAllowsRetryAndNextRevision()
    {
        var schema = new RuleSetBuilder().Build(1);
        var manager = new RuleVersionManager(schema, new CompositeRuleValidator([]));
        manager.Confirm(1);
        var failure = new InvalidOperationException("Publication failed.");
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() =>
            manager.WithConfirmed(1, _ => throw failure)));

        manager.WithConfirmed(1, version => Assert.True(version.IsConfirmed));
        manager.UpdateSchema(schema);
        Assert.False(manager.Current.IsConfirmed);
        manager.Confirm(2);
        Assert.Equal(2, manager.RequireConfirmed(2).Version);
    }

    [Fact]
    public async Task UpdateWinsAgainstLastVoteForPreviousRevision()
    {
        var original = new RuleSetBuilder().Build(1);
        var revised = new RuleSetBuilder().Build(1);
        using var validating = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var voting = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(5);
        var validator = new Moq.Mock<IRuleValidator>();
        validator.Setup(x => x.Validate(original)).Returns(ValidationResult.Valid);
        validator.Setup(x => x.Validate(revised)).Returns(() =>
        {
            validating.Set();
            Assert.True(release.Wait(timeout));
            return ValidationResult.Valid;
        });
        var agreement = new MultiPartyRuleAgreement(original, validator.Object, ["a", "b"]);
        Assert.False(agreement.ConfirmByParticipant("a", 1));
        var update = Task.Run(() => agreement.UpdateSchema(revised));
        var lastVote = Task.Run(() =>
        {
            Assert.True(validating.Wait(timeout));
            voting.Set();
            return Assert.Throws<InvalidOperationException>(() => agreement.ConfirmByParticipant("b", 1));
        });
        try { Assert.True(voting.Wait(timeout)); }
        finally { release.Set(); }
        await Task.WhenAll(update, lastVote).WaitAsync(timeout);
        Assert.Equal("Stale rules confirmation.", (await lastVote).Message);
        Assert.False(agreement.Current.IsConfirmed);
        Assert.False(agreement.ConfirmByParticipant("b", 2));
        Assert.True(agreement.ConfirmByParticipant("a", 2));
    }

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
        Assert.Throws<ArgumentNullException>(() => agreement.ConfirmByParticipant(null!, 2));
        Assert.Throws<ArgumentException>(() => agreement.ConfirmByParticipant(" ", 2));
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
    public async Task SchemaUpdateWaitsForConfirmedRevisionPublication()
    {
        var original = new RuleSetBuilder().Build(1);
        var revised = new RuleSetBuilder().Build(2);
        using var publishing = new ManualResetEventSlim();
        using var updating = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(5);
        var validator = new Moq.Mock<IRuleValidator>(Moq.MockBehavior.Strict);
        validator.Setup(x => x.Validate(original)).Returns(ValidationResult.Valid);
        var publicationFinished = 0;
        validator.Setup(x => x.Validate(revised)).Returns(() =>
        {
            Assert.Equal(1, Volatile.Read(ref publicationFinished));
            return ValidationResult.Valid;
        });
        var manager = new RuleVersionManager(original, validator.Object);
        manager.Confirm(1);
        var context = new Moq.Mock<IRuleActivationContext>(Moq.MockBehavior.Strict);
        context.SetupGet(x => x.Admission).Returns(manager);
        context.SetupGet(x => x.ExpectedVersion).Returns(1);
        context.Setup(x => x.Publish(Moq.It.IsAny<RuleSet>(), Moq.It.IsAny<IReadOnlyGameItem>()))
            .Callback<RuleSet, IReadOnlyGameItem>((rules, adapter) =>
            {
                publishing.Set();
                Assert.True(release.Wait(timeout));
                Assert.Same(original, rules);
                Assert.Equal(original.SchemaVersion, Assert.IsType<int>(adapter.GetProperty("SchemaVersion")));
                Assert.Same(original, manager.Current.Schema);
                Assert.True(manager.Current.IsConfirmed);
                Volatile.Write(ref publicationFinished, 1);
            });

        var apply = Task.Run(new ApplyConfirmedRulesCommand(context.Object).Execute);
        var update = Task.Run(() =>
        {
            Assert.True(publishing.Wait(timeout));
            updating.Set();
            manager.UpdateSchema(revised);
        });
        try
        {
            Assert.True(updating.Wait(timeout));
        }
        finally
        {
            release.Set();
            await Task.WhenAll(apply, update).WaitAsync(timeout);
        }

        context.Verify(x => x.Publish(original, Moq.It.IsAny<IReadOnlyGameItem>()), Moq.Times.Once);
        Assert.Same(revised, manager.Current.Schema);
        Assert.Equal(2, manager.Current.Version);
        Assert.False(manager.Current.IsConfirmed);
    }

    [Fact]
    public void SessionStartRequiresQuorumAndTheExactAgreedRevisionAndSnapshot()
    {
        new RulesSchemaModule([]).Register();
        new RulesValidationModule([]).Register();
        new RuleVersioningModule().Register();
        var original = new RuleSetBuilder().Build(1);
        var revised = new RuleSetBuilder().Build(2);
        Assert.Throws<ArgumentException>(() => IoC.Resolve<NegotiatedRuleSession>("Rules.Session.Create", original));
        var session = IoC.Resolve<NegotiatedRuleSession>("Rules.Session.Create", original, new[] { "a", "b" });
        Assert.Throws<ArgumentNullException>(() => session.Start(1, null!));
        Assert.False(session.Agreement.ConfirmByParticipant("a", 1));
        Assert.Throws<InvalidOperationException>(() => session.Start(1, original));
        Assert.True(session.Agreement.ConfirmByParticipant("b", 1));
        session.Agreement.UpdateSchema(revised);
        Assert.Throws<InvalidOperationException>(() => session.Start(1, original));
        Assert.Throws<InvalidOperationException>(() => session.Start(2, revised));
        Assert.False(session.Agreement.ConfirmByParticipant("a", 2));
        Assert.True(session.Agreement.ConfirmByParticipant("b", 2));
        Assert.Throws<InvalidOperationException>(() => session.Start(2, original));
        var scope = session.Start(2, revised);
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<RuleSet>("Rules.Active.Set"));
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Same(revised, IoC.Resolve<RuleSet>("Rules.Active.Set"));
            var view = IoC.Resolve<IReadOnlyGameItem>("Rules.Active.Adapter");
            Assert.Equal(2, view.GetProperty("SchemaVersion"));
            Assert.IsNotAssignableFrom<IGameItem>(view);
        }), scope).Execute();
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
                Assert.Throws<InvalidOperationException>(apply.Execute);
                Assert.Same(view, IoC.Resolve<IReadOnlyGameItem>("Rules.Active.Adapter"));
                agreement.UpdateSchema(schema);
                Assert.Throws<InvalidOperationException>(apply.Execute);
                Assert.Same(view, IoC.Resolve<IReadOnlyGameItem>("Rules.Active.Adapter"));
            }), scope).Execute();
        }
    }
}