using System.Reflection;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public class RulesNegotiationSafetyTests
{
    private static RuleSet Rules(double speed = 5) => new RuleSetBuilder()
        .With("ProjectileSpeed", RuleValue.OfNumber(speed))
        .With("ProjectileDamage", RuleValue.OfInteger(10))
        .With("HasWeapon", RuleValue.OfBoolean(true)).Build(1);

    private static IRuleValidator Validator() => new CompositeRuleValidator(
        new StandardValidatorsSource().Create(new RuleCatalog(1, [new ProjectileRulesSource()])));

    [Fact]
    public void ConfirmationIsBoundToVersionAndSnapshotsCannotBeChanged()
    {
        var manager = new RuleVersionManager(Rules(), Validator());
        var old = manager.Current;
        var command = new ConfirmRulesCommand(new RuleConfirmationContext(manager));
        manager.UpdateSchema(Rules(6));
        Assert.Throws<InvalidOperationException>(command.Execute);
        Assert.False(manager.Current.IsConfirmed);
        manager.Confirm(2);
        Assert.True(manager.Current.IsConfirmed);
        Assert.False(old.IsConfirmed);
        Assert.Equal(1, old.Version);
        Assert.All(typeof(RuleVersion).GetProperties(), property => Assert.Null(property.SetMethod));
        Assert.DoesNotContain(typeof(RuleVersion).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
            method => !method.IsSpecialName);
        Assert.Throws<ArgumentNullException>(() => new RuleConfirmationContext(null!));
    }

    [Fact]
    public void InvalidInitialAndUpdatedRulesAreRejectedBeforeMutation()
    {
        var validator = Validator();
        Assert.Throws<ArgumentException>(() => new RuleVersionManager(Rules(-1), validator));
        Assert.Throws<ArgumentNullException>(() => new RuleVersionManager(Rules(), null!));
        var manager = new RuleVersionManager(Rules(), validator);
        var current = manager.Current;
        Assert.Throws<ArgumentException>(() => manager.UpdateSchema(Rules(-1)));
        Assert.Same(current, manager.Current);
        Assert.Throws<InvalidOperationException>(() => manager.Confirm(2));
        Assert.False(current.IsConfirmed);
        Assert.Equal(5, current.Schema.Values["ProjectileSpeed"].Number);
        Assert.Throws<ArgumentException>(() => manager.UpdateSchema(new RuleSetBuilder()
            .With("ProjectileSpeed", default).Build(1)));
        Assert.Throws<ArgumentException>(() => manager.UpdateSchema(new RuleSetBuilder()
            .With("ProjectileSpeed", new RuleValue(RuleKind.Boolean, -1, false, new NumericRuleValueCodec(false))).Build(1)));
        Assert.Same(current, manager.Current);
    }

    private sealed class DefinitionSource(params RuleDefinition[] definitions) : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions => definitions;
    }

    private sealed class TextCodec : IRuleValueCodec
    {
        public string TypeId => "test.text";
        public bool IsNumeric => false;
        public bool TryParse(string text, out RuleValue value, out string error)
        {
            value = new RuleValue(RuleKind.Custom, 0, false, this, text);
            error = string.Empty;
            return true;
        }
        public string Format(RuleValue value) => value.Text;
    }

    [Fact]
    public void CustomStringCodecExtendsParserFormattingAndValidationWithoutCentralChanges()
    {
        var codec = new TextCodec();
        var catalog = new RuleCatalog(1, [new DefinitionSource(new RuleDefinition("Title", RuleKind.Custom, Codec: codec))]);
        var result = new RuleTextParser(catalog).Parse("Title = Space Battle");
        Assert.True(result.IsSuccess);
        var rules = result.RuleSet!;
        Assert.Equal("Space Battle", rules.Values["Title"].ToString());
        Assert.True(new CompositeRuleValidator(new StandardValidatorsSource().Create(catalog)).Validate(rules).IsValid);
        Assert.Contains("12:Space Battle", rules.ToCanonicalText());
        Assert.NotEqual(rules.ToCanonicalText(), new RuleSet(2, rules.Values).ToCanonicalText());
    }

    [Fact]
    public void CanonicalRulesDistinguishEmbeddedNewlineFromNewRuleAndIncludeType()
    {
        var codec = new TextCodec();
        RuleValue Text(string value) => new(RuleKind.Custom, 0, false, codec, value);
        var inline = new RuleSetBuilder().With("A", Text("x\nB=y")).Build(1);
        var separate = new RuleSetBuilder().With("A", Text("x")).With("B", Text("y")).Build(1);
        Assert.NotEqual(inline.ToCanonicalText(), separate.ToCanonicalText());
        var stringNumber = new RuleSetBuilder().With("A", Text("5")).Build(1);
        var number = new RuleSetBuilder().With("A", RuleValue.OfNumber(5)).Build(1);
        Assert.NotEqual(stringNumber.ToCanonicalText(), number.ToCanonicalText());
    }

    [Fact]
    public void ExposedCollectionsAreReadOnlyAndCopyInputs()
    {
        var errors = new[] { "bad" };
        var parse = ParseResult.Failure(errors);
        var validation = ValidationResult.Failed(errors);
        errors[0] = "changed";
        Assert.Equal("bad", Assert.Single(parse.Errors));
        Assert.Equal("bad", Assert.Single(validation.Errors));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)parse.Errors).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<string>)validation.Errors).Clear());
        var catalog = new RuleCatalog(1, [new ProjectileRulesSource()]);
        Assert.Throws<NotSupportedException>(() => ((IList<RuleDefinition>)catalog.All).Clear());
        Assert.True(catalog.TryFind("HasWeapon", out _));
    }

    [Fact]
    public void DefinitionBoundsAndKindsAreChecked()
    {
        foreach (var definition in new[]
        {
            new RuleDefinition("x", (RuleKind)999),
            new RuleDefinition("x", RuleKind.Custom),
            new RuleDefinition("x", RuleKind.Number, Min: double.NaN),
            new RuleDefinition("x", RuleKind.Number, Max: double.PositiveInfinity),
            new RuleDefinition("x", RuleKind.Number, Min: 2, Max: 1),
            new RuleDefinition("x", RuleKind.Boolean, Min: 0),
            new RuleDefinition("x", RuleKind.Boolean, Max: 1),
            new RuleDefinition("x", RuleKind.Custom, Codec: new EmptyIdCodec())
        }) Assert.Throws<InvalidOperationException>(() => new RuleCatalog(1, [new DefinitionSource(definition)]));
        Assert.Throws<ArgumentNullException>(() => new RuleCatalog(1, [new DefinitionSource(new RuleDefinition[] { null! })]));
        Assert.Single(new RuleCatalog(1, [new DefinitionSource(new RuleDefinition("x", RuleKind.Integer, Min: 0))]).All);
        Assert.Single(new RuleCatalog(1, [new DefinitionSource(new RuleDefinition("x", RuleKind.Number, Max: 1))]).All);
    }

    private sealed class EmptyIdCodec : IRuleValueCodec
    {
        public string TypeId => " ";
        public bool IsNumeric => false;
        public bool TryParse(string text, out RuleValue value, out string error) => throw new NotSupportedException();
        public string Format(RuleValue value) => throw new NotSupportedException();
    }

    [Fact]
    public void ModulesCopySourceArraysAndGameRegistrationsAreIndependent()
    {
        using var fixture = new IocFixture();
        IRuleDefinitionSource[] sources = [new ProjectileRulesSource()];
        var schemaModule = new RulesSchemaModule(sources);
        sources[0] = new DefinitionSource();
        schemaModule.Register();
        Assert.Equal(3, IoC.Resolve<IRuleCatalog>("Rules.Catalog").All.Count);
        IRuleValidatorSource[] validators = [new StandardValidatorsSource()];
        var validationModule = new RulesValidationModule(validators);
        validators[0] = new RejectSource();
        validationModule.Register();
        Assert.True(IoC.Resolve<IRuleValidator>("Rules.Validator").Validate(Rules()).IsValid);
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var first = IoC.Resolve<Scope>("Scopes.New", parent);
        var second = IoC.Resolve<Scope>("Scopes.New", parent);
        IoC.Resolve<ICommand>("Scopes.Current.Set", first).Execute();
        new RuleVersioningModule().Register();
        var manager1 = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", Rules());
        IoC.Resolve<ICommand>("Scopes.Current.Set", second).Execute();
        new RuleVersioningModule().Register();
        var manager2 = IoC.Resolve<IRuleVersionManager>("Rules.Versioning.Manager", Rules());
        manager1.UpdateSchema(Rules(6));
        manager1.Confirm(2);
        Assert.Equal(1, manager2.Current.Version);
        Assert.False(manager2.Current.IsConfirmed);
        Assert.NotSame(manager1, manager2);
        Assert.Equal(5, manager2.Current.Schema.Values["ProjectileSpeed"].Number);
    }

    private sealed class RejectSource : IRuleValidatorSource
    {
        public IEnumerable<IRuleValidator> Create(IRuleCatalog catalog) => throw new NotSupportedException();
    }
}
