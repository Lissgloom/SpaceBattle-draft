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
    [Theory]
    [InlineData("Rules.Parse", "Rules.Catalog")]
    [InlineData("Rules.ParseAndValidate", "Rules.Validator")]
    [InlineData("Rules.Versioning.Apply", "Rules.Versioning.Manager")]
    [InlineData("Rules.Commands.ValidateRules", "Rules.Commands.ParseRules")]
    public void ConflictAndFrozenScopeRejectWholeRegistration(string conflictingKey, string unpublishedKey)
    {
        using var fixture = new IocFixture();
        Action register = conflictingKey switch
        {
            "Rules.Parse" => new RulesSchemaModule().Register,
            "Rules.ParseAndValidate" => new RulesValidationModule().Register,
            "Rules.Versioning.Apply" => new RuleVersioningModule().Register,
            _ => () => CommandRegistrar.RegisterTypes([typeof(ParseRulesCommand), typeof(ValidateRulesCommand)])
        };
        var sentinel = new object();
        IoC.Resolve<ICommand>("IoC.Register", conflictingKey, _ => sentinel).Execute();
        Assert.Contains(conflictingKey, Assert.Throws<InvalidOperationException>(register).Message, StringComparison.Ordinal);
        Assert.Same(sentinel, IoC.Resolve<object>(conflictingKey));
        var current = IoC.Resolve<Scope>("Scopes.Current");
        Assert.False(current.ContainsLocalKey(unpublishedKey));
        current.Freeze();
        Assert.Equal("The scope is frozen.", Assert.Throws<InvalidOperationException>(register).Message);
        Assert.False(current.ContainsLocalKey(unpublishedKey));
    }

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
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ParseResult>("Rules.Parse"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ValidationResult>("Rules.Validate"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<CheckedRules>("Rules.ParseAndValidate"));
    }

    [Fact]
    public void VersionsIncreaseAcrossMultipleUpdatesAndKeepHistoricalSchema()
    {
        var first = new RuleSetBuilder().Build(1);
        var manager = new RuleVersionManager(first, new CompositeRuleValidator([]));
        var historical = manager.Current;
        manager.Confirm(manager.Current.Version);
        manager.UpdateSchema(new RuleSetBuilder().Build(1));
        manager.UpdateSchema(new RuleSetBuilder().Build(1));
        Assert.Equal(3, manager.Current.Version);
        Assert.False(manager.Current.IsConfirmed);
        Assert.Same(first, historical.Schema);
        Assert.False(historical.IsConfirmed);
        Assert.Throws<ArgumentNullException>(() => manager.UpdateSchema(null!));
        Assert.Equal(3, manager.Current.Version);
        Assert.Throws<ArgumentNullException>(() => new RuleVersion(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RuleVersion(first, 0));
    }

    [Fact]
    public void VersionRegistrationOwnsOneManagerAndConfirmationHasNoResolveTimeMutation()
    {
        using var scope = new IocFixture();
        new RulesSchemaModule([]).Register();
        new RulesValidationModule([]).Register();
        new RuleVersioningModule().Register();
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Rules.Versioning.Confirm"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager"));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", "wrong"));
        var manager = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", new RuleSetBuilder().Build(1));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager"));
        Assert.Same(manager, IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", manager.Current.Schema));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Rules.Versioning.Confirm", manager.Current.Schema));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleStartAdmission>("Rules.Versioning.StartAdmission", 1));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Rules.Versioning.Apply", manager, 0));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Rules.Versioning.Apply", manager));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<IRuleCatalog>("Rules.Catalog", 1));
        var command = IoC.Resolve<ICommand>("Rules.Versioning.Confirm");
        Assert.False(manager.Current.IsConfirmed);
        command.Execute();
        command.Execute();
        Assert.True(manager.Current.IsConfirmed);
    }
}
