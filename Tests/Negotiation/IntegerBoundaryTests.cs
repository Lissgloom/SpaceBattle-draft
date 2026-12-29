using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Adapters;
using SpaceBattle.Lib.Negotiation.Versioning;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class IntegerBoundaryTests
{
    private sealed class Source(double? bound) : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions =>
            [new RuleDefinition("TotalTicks", RuleKind.Integer, Min: bound, Max: bound)];
    }

    private static RuleSet Ticks(RuleValue value) => new RuleSetBuilder().With("TotalTicks", value).Build(1);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PartialIntegerCannotEnterSnapshot(bool fractional)
    {
        var value = default(RuleValue) with { Codec = RuleValue.OfInteger(1L).Codec };
        if (fractional) value = value with { Number = 1.5 };
        RejectValue(value);
    }

    [Theory]
    [InlineData(RuleKind.Number)]
    [InlineData(RuleKind.Boolean)]
    [InlineData(RuleKind.Custom)]
    [InlineData((RuleKind)99)]
    public void IntegerFormatterRequiresAnExactValue(RuleKind kind) =>
        RejectValue(new RuleValue(kind, 1d, false, new NumericRuleValueCodec(true)));

    private static void RejectValue(RuleValue value)
    {
        Assert.Contains("TotalTicks", Assert.Throws<ArgumentException>(() => Ticks(value)).Message);
        Assert.Contains("TotalTicks", Assert.Throws<ArgumentException>(() =>
            new RuleSet(1, [new("TotalTicks", value)])).Message);
    }

    [Theory]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    [InlineData(9007199254740993L)]
    public void PositionalConstructorPreservesInt64(long exact)
    {
        var value = new RuleValue(RuleKind.Integer, exact, false, new NumericRuleValueCodec(true));
        Assert.Equal(exact, value.IntegerNumber);
        Assert.Equal(Ticks(RuleValue.OfInteger(exact)).ToCanonicalText(), Ticks(value).ToCanonicalText());
    }

    [Fact]
    public void CodecDiagnosticIdentifiesBothCodecs()
    {
        var validator = new KnownRulesValidator(new RuleCatalog(1, [new Source(null)]));
        var rules = Ticks(new RuleValue(RuleKind.Integer, 1L, false, new BooleanRuleValueCodec()));
        Assert.Equal("Rule 'TotalTicks' has codec 'boolean', expected 'integer'",
            Assert.Single(validator.Validate(rules).Errors));
    }

    [Theory]
    [InlineData(1000000000000000000L, 1e18)]
    [InlineData(long.MinValue, -9223372036854775808d)]
    [InlineData(0L, -0.0d)]
    [InlineData(72057594037927936L, 72057594037927936d)]
    public void SameIntegerAlwaysHasSameEncoding(long exact, double number)
    {
        var value = RuleValue.OfInteger(number);
        Assert.Equal(exact, value.IntegerNumber);
        Assert.Equal(Ticks(RuleValue.OfInteger(exact)).ToCanonicalText(), Ticks(value).ToCanonicalText());
        var constructed = new RuleValue(RuleKind.Integer, number, false, new NumericRuleValueCodec(true));
        Assert.Equal(exact, constructed.IntegerNumber);
        Assert.Equal(value.ToString(), constructed.ToString());
        Assert.Equal(exact, (value with { Number = number }).IntegerNumber);
    }

    [Fact]
    public void SameRoundedDoubleDoesNotIdentifyDifferentRules()
    {
        using var fixture = new IocFixture();
        new RulesSchemaModule(new Source(null)).Register();
        new RulesValidationModule().Register();
        new RuleVersioningModule().Register();
        var first = Ticks(RuleValue.OfInteger(72057594037927936d));
        var second = Ticks(RuleValue.OfInteger(72057594037927940L));
        Assert.Equal("SpaceBattle.Rules/1;1:110:TotalTicks1:07:integer17:72057594037927936", first.ToCanonicalText());
        Assert.Equal("SpaceBattle.Rules/1;1:110:TotalTicks1:07:integer17:72057594037927940", second.ToCanonicalText());
        const string key = "Rules.Versioning.Manager";
        var manager = IoC.Resolve<IRuleVersionManager>(key, second);
        manager.Confirm(1);
        Assert.Throws<InvalidOperationException>(() => IoC.Resolve<IRuleVersionManager>(key, first));
        Assert.Same(second, manager.Current.Schema);
        Assert.True(manager.Current.IsConfirmed);
    }

    [Theory]
    [InlineData(101L, 10d)]
    [InlineData(0L, 50d)]
    [InlineData(10L, 2.5d)]
    public void InconsistentCopyCannotReplaceSchemaOrLoseVotes(long exact, double number)
    {
        var schema = Ticks(RuleValue.OfInteger(1L));
        var validator = new RangeValidator(new RuleCatalog(1, [new Source(null)]));
        var agreement = new MultiPartyRuleAgreement(schema, validator, ["a", "b"]);
        Assert.False(agreement.ConfirmByParticipant("a", 1));
        Assert.Throws<ArgumentException>(() => agreement.UpdateSchema(Ticks(RuleValue.OfInteger(exact) with { Number = number })));
        Assert.Same(schema, agreement.Current.Schema);
        Assert.Equal(1, agreement.Current.Version);
        Assert.True(agreement.ConfirmByParticipant("b", 1));
        Assert.Equal(2.5, (RuleValue.OfNumber(1) with { Number = 2.5 }).Number);
    }

    private static RuleSet Parse(string text) =>
        new RuleTextParser(new RuleCatalog(1, [new Source(null)])).Parse("TotalTicks=" + text).RuleSet!;

    [Theory]
    [InlineData(1e30)]
    [InlineData(-1e30)]
    [InlineData(9223372036854775808d)]
    [InlineData(2.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void LegacyDoubleCannotExceedIntegerRange(double value)
    {
        Assert.Throws<ArgumentException>(() => RuleValue.OfInteger(value));
        Assert.Throws<ArgumentException>(() => new RuleValue(RuleKind.Integer, value, false, new NumericRuleValueCodec(true)));
    }

    [Theory]
    [InlineData(true, "integer", "9007199254740993")]
    [InlineData(false, "number", "3.25")]
    public void LegacyCodecPreservesPublicContract(bool integer, string type, string text)
    {
        var codec = new NumericRuleValueCodec(integer);
        Assert.True(codec.IsNumeric);
        Assert.Equal(type, codec.TypeId);
        Assert.True(codec.TryParse(text, out var value, out var error), error);
        Assert.Same(codec, value.Codec);
        Assert.Equal(text, codec.Format(value));
        Assert.False(codec.TryParse("invalid", out _, out _));
        Assert.Equal("5", RuleValue.OfInteger(5d).ToString());
    }

    [Fact]
    public void AdjacentIntegersHaveDistinctSnapshots()
    {
        var first = Parse("9007199254740992");
        var next = Parse("9007199254740993");
        Assert.NotEqual(first.ToCanonicalText(), next.ToCanonicalText());
        Assert.NotEqual(first, next);
        Assert.NotEqual(first.Values["TotalTicks"], next.Values["TotalTicks"]);
        var range = new RangeValidator(new RuleCatalog(1, [new Source(9007199254740992)]));
        Assert.True(range.Validate(first).IsValid);
        Assert.False(range.Validate(next).IsValid);
        var negative = new RangeValidator(new RuleCatalog(1, [new Source(-9007199254740992)]));
        Assert.False(negative.Validate(Parse("-9007199254740993")).IsValid);
    }

    [Theory]
    [InlineData("9223372036854775807", long.MaxValue, "SpaceBattle.Rules/1;1:110:TotalTicks1:07:integer19:9223372036854775807")]
    [InlineData("-9223372036854775808", long.MinValue, "SpaceBattle.Rules/1;1:110:TotalTicks1:07:integer20:-9223372036854775808")]
    public void PreservesEndpoints(string text, long number, string expected)
    {
        Assert.Equal(text, Parse(text).Values["TotalTicks"].ToString());
        Assert.Equal(text, RuleValue.OfInteger(number).ToString());
        Assert.Equal(expected, Parse(text).ToCanonicalText());
        Assert.Equal(expected, Ticks(RuleValue.OfInteger(number)).ToCanonicalText());
        var adapter = new RuleSetAdapter(Parse(text));
        Assert.Equal(number, Assert.IsType<RuleValue>(adapter.GetProperty("TotalTicks")).IntegerNumber);
    }

    [Theory]
    [InlineData("9223372036854775808")]
    [InlineData("-9223372036854775809")]
    [InlineData("10.0000000000000001")]
    [InlineData("3.5")]
    [InlineData("1e30")]
    [InlineData("1e1")]
    [InlineData("10\0")]
    public void RejectsNonInt64Text(string text)
    {
        var result = new RuleTextParser(new RuleCatalog(1, [new Source(null)])).Parse("TotalTicks=" + text);
        Assert.False(result.IsSuccess);
        Assert.Contains("Int64", Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ConstructionRequiresCodec(bool builder)
    {
        var error = Assert.Throws<ArgumentException>(() => builder
            ? new RuleSetBuilder().With("TotalTicks", default).Build(1)
            : new RuleSet(1, [new("TotalTicks", default)]));
        Assert.Contains("TotalTicks", error.Message);
    }
}
