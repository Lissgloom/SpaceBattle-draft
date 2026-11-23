using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public class RulesValidationTests
{
    private static IDisposable Arrange(params IRuleValidatorSource[] extra)
    {
        var scope = new IocFixture();
        new RulesSchemaModule().Register();
        if (extra.Length == 0)
            new RulesValidationModule().Register();
        else
            new RulesValidationModule(extra).Register();
        return scope;
    }

    private static RuleSet Make(double speed = 5, double damage = 10, bool weapon = true, int version = RulesSchemaModule.CurrentSchemaVersion) =>
        new RuleSetBuilder()
            .With("ProjectileSpeed", RuleValue.OfNumber(speed))
            .With("ProjectileDamage", RuleValue.OfInteger(damage))
            .With("HasWeapon", RuleValue.OfBoolean(weapon))
            .Build(version);

    private static ValidationResult Validate(RuleSet? set) => IoC.Resolve<ValidationResult>("Rules.Validate", set!);

    [Fact]
    public void Validate_CorrectRules_IsValid()
    {
        using var _ = Arrange();
        Assert.True(Validate(Make()).IsValid);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(10.0)]
    public void Validate_SpeedAtBoundaries_IsValid(double speed)
    {
        using var _ = Arrange();
        Assert.True(Validate(Make(speed: speed)).IsValid);
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(10.5)]
    public void Validate_SpeedOutOfRange_IsInvalid(double speed)
    {
        using var _ = Arrange();

        var result = Validate(Make(speed: speed));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("ProjectileSpeed"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void Validate_DamageAtBoundaries_IsValid(double damage)
    {
        using var _ = Arrange();
        Assert.True(Validate(Make(damage: damage)).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-5)]
    public void Validate_DamageOutOfRange_IsInvalid(double damage)
    {
        using var _ = Arrange();

        var result = Validate(Make(damage: damage));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("ProjectileDamage"));
    }

    [Fact]
    public void Validate_FractionalInteger_IsInvalid()
    {
        using var _ = Arrange();

        var result = Validate(Make(damage: 1.5));

        Assert.Contains(result.Errors, e => e.Contains("must be an integer"));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_NonFiniteSpeed_IsInvalid(double speed)
    {
        using var _ = Arrange();

        var result = Validate(Make(speed: speed));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("finite"));
    }

    [Fact]
    public void Validate_WeaponDisabled_IsContradiction()
    {
        using var _ = Arrange();

        var result = Validate(Make(weapon: false));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Weapon is required"));
    }

    [Fact]
    public void Validate_MissingRequiredRule_IsInvalid()
    {
        using var _ = Arrange();
        var set = new RuleSetBuilder()
            .With("ProjectileSpeed", RuleValue.OfNumber(5))
            .With("ProjectileDamage", RuleValue.OfInteger(10))
            .Build(RulesSchemaModule.CurrentSchemaVersion);

        var result = Validate(set);

        Assert.Contains(result.Errors, e => e.Contains("'HasWeapon' is missing"));
    }

    [Fact]
    public void Validate_UnknownRule_IsInvalid()
    {
        using var _ = Arrange();
        var set = new RuleSetBuilder()
            .With("ProjectileSpeed", RuleValue.OfNumber(5))
            .With("ProjectileDamage", RuleValue.OfInteger(10))
            .With("HasWeapon", RuleValue.OfBoolean(true))
            .With("WarpDrive", RuleValue.OfBoolean(true))
            .Build(RulesSchemaModule.CurrentSchemaVersion);

        var result = Validate(set);

        Assert.Contains(result.Errors, e => e.Contains("Unknown rule 'WarpDrive'"));
    }

    [Fact]
    public void Validate_WrongValueKind_ReportsKindOnly_NotRange()
    {
        using var _ = Arrange();
        var set = new RuleSetBuilder()
            .With("ProjectileSpeed", RuleValue.OfBoolean(true))
            .With("ProjectileDamage", RuleValue.OfInteger(10))
            .With("HasWeapon", RuleValue.OfBoolean(true))
            .Build(RulesSchemaModule.CurrentSchemaVersion);

        var result = Validate(set);

        var error = Assert.Single(result.Errors);
        Assert.Contains("has kind", error);
    }

    [Fact]
    public void Validate_UnsupportedSchemaVersion_IsInvalid()
    {
        using var _ = Arrange();

        var result = Validate(Make(version: 99));

        Assert.Contains(result.Errors, e => e.Contains("Unsupported schema version 99"));
    }

    [Fact]
    public void Validate_CollectsAllErrors_NotJustFirst()
    {
        using var _ = Arrange();

        var result = Validate(Make(speed: 100, damage: 0, weapon: false));

        Assert.Equal(3, result.Errors.Count);
    }

    [Fact]
    public void Validate_NullRuleSet_ReturnsFailure_NotException()
    {
        using var _ = Arrange();

        var result = Validate(null);

        Assert.False(result.IsValid);
        Assert.Contains("null", result.Errors.Single());
    }

    [Fact]
    public void Validate_BeforeModulesRegistered_Throws()
    {
        using var scope = new IocFixture();
        Assert.Throws<KeyNotFoundException>(() => Validate(Make()));
    }

    [Fact]
    public void Validators_AreIsolatedBetweenScopes()
    {
        using var outer = new IocFixture();
        new RulesSchemaModule().Register();
        var parent = IoC.Resolve<Scope>("Scopes.Current");

        using (var inner = new IocFixture())
        {
            IoC.Resolve<ICommand>("Scopes.Current.Set", IoC.Resolve<Scope>("Scopes.New", parent)).Execute();
            new RulesValidationModule().Register();
            Assert.True(Validate(Make()).IsValid);
        }

        Assert.Throws<KeyNotFoundException>(() => Validate(Make()));
    }

    // ---- ParseAndValidate (макрокоманда) ----

    private const string ValidText = "ProjectileSpeed = 5\nProjectileDamage = 10\nHasWeapon = true";

    private static CheckedRules Check(string? text) => IoC.Resolve<CheckedRules>("Rules.ParseAndValidate", text!);

    [Fact]
    public void ParseAndValidate_ValidText_IsAcceptable()
    {
        using var _ = Arrange();

        var checkedRules = Check(ValidText);

        Assert.True(checkedRules.IsAcceptable);
        Assert.NotNull(checkedRules.RuleSet);
    }

    [Fact]
    public void ParseAndValidate_OutOfRangeText_ParsesButIsNotAcceptable()
    {
        using var _ = Arrange();

        var checkedRules = Check("ProjectileSpeed = 999\nProjectileDamage = 10\nHasWeapon = true");

        Assert.False(checkedRules.IsAcceptable);
        Assert.NotNull(checkedRules.RuleSet);
        Assert.Contains(checkedRules.Validation.Errors, e => e.Contains("ProjectileSpeed"));
    }

    [Fact]
    public void ParseAndValidate_GarbageText_ReportsParseErrors_WithoutSecondaryNoise()
    {
        using var _ = Arrange();

        var checkedRules = Check("это не правила");

        Assert.False(checkedRules.IsAcceptable);
        Assert.Null(checkedRules.RuleSet);
        Assert.DoesNotContain(checkedRules.Validation.Errors, e => e.Contains("RuleSet is null"));
        Assert.Contains(checkedRules.Validation.Errors, e => e.Contains("expected 'Key = value'"));
    }

    [Fact]
    public void ParseAndValidate_NullText_IsNotAcceptable()
    {
        using var _ = Arrange();

        var checkedRules = Check(null);

        Assert.False(checkedRules.IsAcceptable);
        Assert.Null(checkedRules.RuleSet);
    }

    // ---- Расширение без изменения существующего кода (OCP) ----

    private sealed class RejectAllValidator : IRuleValidator
    {
        public ValidationResult Validate(RuleSet ruleSet) => ValidationResult.Failed(new[] { "custom: rejected" });
    }

    private sealed class RejectAllSource : IRuleValidatorSource
    {
        public IEnumerable<IRuleValidator> Create(IRuleCatalog catalog) => new IRuleValidator[] { new RejectAllValidator() };
    }

    [Fact]
    public void CustomValidatorSource_IsAppliedAlongsideStandardOnes()
    {
        using var _ = Arrange(new StandardValidatorsSource(), new RejectAllSource());

        var result = Validate(Make());

        Assert.Equal(new[] { "custom: rejected" }, result.Errors);
    }

    // ---- Composite и команда по отдельности ----

    private sealed class FixedValidator : IRuleValidator
    {
        private readonly string[] _errors;
        public FixedValidator(params string[] errors) => _errors = errors;
        public ValidationResult Validate(RuleSet ruleSet) =>
            _errors.Length == 0 ? ValidationResult.Valid : ValidationResult.Failed(_errors);
    }

    [Fact]
    public void Composite_Empty_IsValid()
    {
        Assert.True(new CompositeRuleValidator(Array.Empty<IRuleValidator>()).Validate(Make()).IsValid);
    }

    [Fact]
    public void Composite_AggregatesErrorsInChildOrder()
    {
        var composite = new CompositeRuleValidator(new IRuleValidator[]
        {
            new FixedValidator("a", "b"),
            new FixedValidator(),
            new FixedValidator("c")
        });

        Assert.Equal(new[] { "a", "b", "c" }, composite.Validate(Make()).Errors);
    }

    [Fact]
    public void Composite_NullChildren_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new CompositeRuleValidator(null!));
    }

    private sealed class FakeValidationTask : IRuleValidationTask
    {
        public RuleSet? RuleSet { get; init; }
        public IRuleValidator Validator { get; init; } = new FixedValidator();
        public ValidationResult? Result { get; private set; }
        public void SetResult(ValidationResult result) => Result = result;
    }

    [Fact]
    public void ValidateRulesCommand_UsesValidatorFromTask()
    {
        var task = new FakeValidationTask { RuleSet = Make(), Validator = new FixedValidator("stub") };
        ICommand command = new ValidateRulesCommand(task);

        command.Execute();

        Assert.Equal("stub", Assert.Single(task.Result!.Errors));
    }

    [Fact]
    public void ValidateRulesCommand_NullRuleSet_SetsFailure()
    {
        var task = new FakeValidationTask { RuleSet = null };

        new ValidateRulesCommand(task).Execute();

        Assert.False(task.Result!.IsValid);
    }
}


