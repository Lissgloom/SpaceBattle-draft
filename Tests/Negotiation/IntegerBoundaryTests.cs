using SpaceBattle.Lib.Negotiation.Schema;
using SpaceBattle.Lib.Negotiation.Validation;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public sealed class IntegerBoundaryTests
{
    private sealed class Source(double? bound) : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions =>
            [new RuleDefinition("TotalTicks", RuleKind.Integer, Min: bound, Max: bound)];
    }

    private static RuleSet Parse(string text) =>
        new RuleTextParser(new RuleCatalog(1, [new Source(null)])).Parse("TotalTicks=" + text).RuleSet!;

    [Theory]
    [InlineData(1e30)]
    [InlineData(-1e30)]
    public void LegacyDoubleCannotExceedIntegerRange(double value)
    {
        var range = new RangeValidator(new RuleCatalog(1, [new Source(null)]));
        Assert.False(range.Validate(new RuleSetBuilder().With("TotalTicks", RuleValue.OfInteger(value)).Build(1)).IsValid);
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
    [InlineData("9223372036854775807", long.MaxValue)]
    [InlineData("-9223372036854775808", long.MinValue)]
    public void PreservesEndpoints(string text, long number)
    {
        Assert.Equal(text, Parse(text).Values["TotalTicks"].ToString());
        Assert.Equal(text, RuleValue.OfInteger(number).ToString());
    }

    [Theory]
    [InlineData("9223372036854775808")]
    [InlineData("-9223372036854775809")]
    [InlineData("10.0000000000000001")]
    [InlineData("3.5")]
    [InlineData("1e30")]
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
