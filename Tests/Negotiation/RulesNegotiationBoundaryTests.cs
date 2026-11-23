using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation;
using SpaceBattle.Lib.Negotiation.Adapters;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public class RulesNegotiationBoundaryTests
{
    [Fact]
    public void NullDependenciesAreRejected()
    {
        var catalog = new RuleCatalog(1, []);
        var parser = new RuleTextParser(catalog);
        var validator = new KnownRulesValidator(catalog);
        Assert.Throws<ArgumentNullException>(() => new KnownRulesValidator(null!));
        Assert.Throws<ArgumentNullException>(() => new RangeValidator(null!));
        Assert.Throws<ArgumentNullException>(() => new RequiredRulesValidator(null!));
        Assert.Throws<ArgumentNullException>(() => new SchemaVersionValidator(null!));
        Assert.Throws<ArgumentNullException>(() => new RuleTextParser(null!));
        Assert.Throws<ArgumentNullException>(() => new RuleSetAdapter(null!));
        Assert.Throws<ArgumentNullException>(() => new RuleParseTask("", null!));
        Assert.Throws<ArgumentNullException>(() => new RuleValidationTask(null, null!));
        Assert.Throws<ArgumentNullException>(() => new ParseAndValidateTask("", null!, validator));
        Assert.Throws<ArgumentNullException>(() => new ParseAndValidateTask("", parser, null!));
        Assert.Throws<ArgumentNullException>(() => new RulesSchemaModule(null!));
        Assert.Throws<ArgumentNullException>(() => new RulesValidationModule(null!));
        Assert.Throws<ArgumentNullException>(() => CommandRegistrar.RegisterCommands(null!));
    }

    [Fact]
    public void OutcomeBeforeAndBetweenCommandsDoesNotAcceptUnvalidatedRules()
    {
        var task = new ParseAndValidateTask("", new RuleTextParser(new RuleCatalog(1, [])), new CompositeRuleValidator([]));
        Assert.Null(task.RuleSet);
        Assert.False(task.Outcome.IsAcceptable);
        new ParseRulesCommand(task).Execute();
        Assert.False(task.Outcome.IsAcceptable);
        new ValidateRulesCommand(task).Execute();
        Assert.True(task.Outcome.IsAcceptable);
        Assert.Throws<ArgumentNullException>(() => task.SetResult((ParseResult)null!));
        Assert.True(task.Outcome.IsAcceptable);
        new ParseRulesCommand(task).Execute();
        Assert.False(task.Outcome.IsAcceptable);
        Assert.Equal("false", RuleValue.OfBoolean(false).ToString());
    }

    [Fact]
    public void MissingModuleArgumentsProduceExpectedFailures()
    {
        using var scope = new IocFixture();
        new RulesSchemaModule().Register();
        new RulesValidationModule().Register();
        Assert.False(IoC.Resolve<ParseResult>("Rules.Parse").IsSuccess);
        Assert.False(IoC.Resolve<ValidationResult>("Rules.Validate").IsValid);
        Assert.False(IoC.Resolve<CheckedRules>("Rules.ParseAndValidate").IsAcceptable);
    }

    [Fact]
    public void VersionsIncreaseAcrossMultipleUpdatesAndKeepHistoricalSchema()
    {
        var first = new RuleSetBuilder().Build(1);
        var manager = new RuleVersionManager(first);
        var historical = manager.Current;
        manager.ConfirmCurrent();
        manager.UpdateSchema(new RuleSetBuilder().Build(1));
        manager.UpdateSchema(new RuleSetBuilder().Build(1));
        Assert.Equal(3, manager.Current.Version);
        Assert.False(manager.Current.IsConfirmed);
        Assert.Same(first, historical.Schema);
        Assert.True(historical.IsConfirmed);
        Assert.Throws<ArgumentNullException>(() => manager.UpdateSchema(null!));
        Assert.Equal(3, manager.Current.Version);
        var version = new RuleVersion(first);
        version.Confirm();
        version.IncrementVersion();
        Assert.Equal(2, version.Version);
        Assert.False(version.IsConfirmed);
        Assert.Throws<ArgumentNullException>(() => new RuleVersion(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RuleVersion(first, 0));
        var maximum = new RuleVersion(first, int.MaxValue);
        maximum.Confirm();
        Assert.Throws<OverflowException>(() => maximum.IncrementVersion());
        Assert.Equal(int.MaxValue, maximum.Version);
        Assert.True(maximum.IsConfirmed);
    }

    [Fact]
    public void VersionRegistrationOwnsOneManagerAndConfirmationHasNoResolveTimeMutation()
    {
        using var scope = new IocFixture();
        new RuleVersioningModule().Register();
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Rules.Versioning.Confirm"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", "wrong"));
        var manager = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", new RuleSetBuilder().Build(1));
        Assert.Same(manager, IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager"));
        var command = IoC.Resolve<ICommand>("Rules.Versioning.Confirm");
        Assert.False(manager.Current.IsConfirmed);
        command.Execute();
        command.Execute();
        Assert.True(manager.Current.IsConfirmed);
    }
}