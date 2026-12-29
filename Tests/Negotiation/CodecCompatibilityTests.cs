using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class CodecCompatibilityTests
{
    [Fact]
    public void FormatterCannotReplaceConfirmedSchemaDuringComparison()
    {
        using var fixture = new IocFixture();
        var codec = new Moq.Mock<IRuleValueCodec>();
        codec.SetupGet(c => c.TypeId).Returns("ticks");
        codec.SetupGet(c => c.IsNumeric).Returns(true);
        Action? hook = null;
        codec.Setup(c => c.Format(Moq.It.IsAny<RuleValue>())).Returns((RuleValue value) =>
        {
            hook?.Invoke();
            return value.IntegerNumber!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        });
        new RulesSchemaModule(new Source(RuleKind.Integer, codec.Object)).Register();
        new RulesValidationModule().Register();
        new RuleVersioningModule().Register();
        RuleSet Ticks(long n) => new RuleSetBuilder().With("TotalTicks", new RuleValue(RuleKind.Integer, n, false, codec.Object)).Build(1);
        var first = Ticks(9007199254740992L);
        var next = Ticks(9007199254740993L);
        var copy = Ticks(9007199254740992L);
        const string key = "Rules.Versioning.Manager";
        var manager = IoC.Resolve<IRuleVersionManager>(key, first);
        manager.Confirm(1);
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleVersionManager>(key, next));
        hook = () => manager.UpdateSchema(next);
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleVersionManager>(key, copy));
        hook = null;
        Assert.Same(first, manager.Current.Schema);
        Assert.True(manager.Current.IsConfirmed);
        Assert.Same(manager, IoC.Resolve<IRuleVersionManager>(key, copy));
        manager.UpdateSchema(next);
        Assert.False(manager.Current.IsConfirmed);
    }

    private sealed class Source(RuleKind kind, IRuleValueCodec? codec) : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions =>
            [new RuleDefinition("TotalTicks", kind, Codec: codec)];
    }

    [Theory]
    [InlineData(RuleKind.Integer, false)]
    [InlineData(RuleKind.Number, true)]
    public void CatalogRejectsOppositeNumericCodec(RuleKind kind, bool integer) =>
        Assert.Contains("TotalTicks", Assert.Throws<ArgumentException>(() =>
            new RuleCatalog(1, [new Source(kind, new NumericRuleValueCodec(integer))])).Message);

    [Fact]
    public void SnapshotRejectsLossyInteger()
    {
        var value = new RuleValue(RuleKind.Integer, 9007199254740993L, false, new NumericRuleValueCodec(false));
        Assert.Contains("TotalTicks", Assert.Throws<ArgumentException>(() =>
            new RuleSetBuilder().With("TotalTicks", value)).Message);
        Assert.Throws<ArgumentException>(() => new RuleSet(1, [new("TotalTicks", value)]));
    }

    [Fact]
    public void DefaultValueHasSafeDisplay() => Assert.Equal(string.Empty, default(RuleValue).ToString());

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SchemaVersionIsMetadata(bool builder)
    {
        var value = RuleValue.OfInteger(2L);
        Assert.Throws<ArgumentException>(() => builder
            ? new RuleSetBuilder().With("SchemaVersion", value).Build(1)
            : new RuleSet(1, [new("SchemaVersion", value)]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AdjacentIntegersCannotShareConfirmation(bool legacy)
    {
        using var fixture = new IocFixture();
        new RulesSchemaModule(new Source(RuleKind.Integer, legacy ? new NumericRuleValueCodec(true) : null)).Register();
        new RulesValidationModule().Register();
        new RuleVersioningModule().Register();
        RuleSet Parse(string number) => IoC.Resolve<ParseResult>("Rules.Parse", "TotalTicks=" + number).RuleSet!;
        var first = Parse("9007199254740992");
        var next = Parse("9007199254740993");
        Assert.NotEqual(first.ToCanonicalText(), next.ToCanonicalText());
        const string key = "Rules.Versioning.Manager";
        var manager = IoC.Resolve<IRuleVersionManager>(key, first);
        manager.Confirm(1);
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleVersionManager>(key, next));
        Assert.Same(first, manager.Current.Schema);
        Assert.True(manager.Current.IsConfirmed);
    }
}
