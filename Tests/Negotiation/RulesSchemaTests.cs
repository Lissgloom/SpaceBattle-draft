using SpaceBattle.Lib.Negotiation.Validation;
using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public class RulesSchemaTests
{
    private const string Valid = "ProjectileSpeed = 5\nProjectileDamage = 10\nHasWeapon = true";

    private static ParseResult Parse(string? text) => IoC.Resolve<ParseResult>("Rules.Parse", text!);

    private static IDisposable Arrange()
    {
        var scope = new IocFixture();
        new RulesSchemaModule().Register();
        return scope;
    }

    private sealed class NamedSource(string key) : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions => [new RuleDefinition(key, RuleKind.Integer)];
    }

    [Theory]
    [InlineData("SchemaVersion")]
    [InlineData("#x")]
    [InlineData("a=b")]
    [InlineData(" X ")]
    [InlineData("a\nb")]
    [InlineData("a\rb")]
    public void RejectsReservedAndUnparseableKeys(string key) =>
        Assert.Throws<ArgumentException>(() => new RuleCatalog(1, [new NamedSource(key)]));

    [Theory]
    [InlineData("X")]
    [InlineData("schemaVersion")]
    public void CustomKeysRoundTrip(string key)
    {
        var catalog = new RuleCatalog(1, [new NamedSource(key)]);
        var rules = new RuleTextParser(catalog).Parse(key + "=7").RuleSet!;
        var adapter = new SpaceBattle.Lib.Negotiation.Adapters.RuleSetAdapter(rules);
        Assert.Equal(7, Assert.IsType<RuleValue>(adapter.GetProperty(key)).Number);
        Assert.Equal(1, adapter.GetProperty("SchemaVersion"));
    }

    [Fact]
    public void Parse_ValidText_ReturnsTypedValues()
    {
        using var _ = Arrange();

        var result = Parse(Valid);

        Assert.True(result.IsSuccess);
        var set = result.RuleSet!;
        Assert.Equal(RulesSchemaModule.CurrentSchemaVersion, set.SchemaVersion);
        Assert.True(set.TryGet("ProjectileSpeed", out var speed));
        Assert.Equal(5.0, speed.Number);
        Assert.True(set.TryGet("ProjectileDamage", out var damage));
        Assert.Equal(RuleKind.Integer, damage.Kind);
        Assert.True(set.TryGet("HasWeapon", out var weapon));
        Assert.True(weapon.Flag);
    }

    [Fact]
    public void Parse_CommentsBlankLinesAndWindowsNewlines_AreHandled()
    {
        using var _ = Arrange();

        var result = Parse("# комментарий\r\n\r\nProjectileSpeed=2.5\r\n  ProjectileDamage =  7  \r\nHasWeapon=FALSE\r\n");

        Assert.True(result.IsSuccess);
        Assert.True(result.RuleSet!.TryGet("ProjectileSpeed", out var speed));
        Assert.Equal(2.5, speed.Number);
        Assert.True(result.RuleSet.TryGet("HasWeapon", out var weapon));
        Assert.False(weapon.Flag);
    }

    [Fact]
    public void ParserReportsNullButModuleRejectsItBeforeResolvingParser()
    {
        using var _ = Arrange();

        Assert.Throws<ArgumentException>(() => Parse(null));
        var result = IoC.Resolve<IRuleTextParser>("Rules.Parser").Parse(null);

        Assert.False(result.IsSuccess);
        Assert.Null(result.RuleSet);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void Parse_EmptyText_ReportsAllRequiredRules()
    {
        using var _ = Arrange();

        var result = Parse("");

        Assert.False(result.IsSuccess);
        Assert.Equal(3, result.Errors.Count);
        Assert.All(result.Errors, e => Assert.Contains("missing", e));
    }

    [Fact]
    public void Parse_UnknownRule_IsRejected()
    {
        using var _ = Arrange();

        var result = Parse(Valid + "\nWarpDrive = 1");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.Contains("unknown rule 'WarpDrive'"));
    }

    [Fact]
    public void Parse_DuplicateRule_IsRejected()
    {
        using var _ = Arrange();

        var result = Parse(Valid + "\nProjectileSpeed = 6");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.Contains("duplicate rule 'ProjectileSpeed'"));
    }

    [Theory]
    [InlineData("ProjectileSpeed 5")]
    [InlineData("= 5")]
    [InlineData("   = 5")]
    public void Parse_MalformedLine_IsRejected(string line)
    {
        using var _ = Arrange();

        var result = Parse(Valid + "\n" + line);

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData("ProjectileSpeed = abc")]
    [InlineData("ProjectileSpeed = NaN")]
    [InlineData("ProjectileSpeed = Infinity")]
    [InlineData("ProjectileSpeed = -Infinity")]
    [InlineData("ProjectileSpeed = 1e9999")]
    [InlineData("ProjectileSpeed =")]
    [InlineData("HasWeapon = yes")]
    [InlineData("HasWeapon = 1")]
    [InlineData("ProjectileDamage = 1.5")]
    [InlineData("ProjectileDamage = ten")]
    public void Parse_InvalidValue_IsRejected(string badLine)
    {
        using var _ = Arrange();
        var key = badLine.Split('=')[0].Trim();
        var others = Valid.Split('\n').Where(l => !l.StartsWith(key)).ToList();

        var result = Parse(string.Join("\n", others) + "\n" + badLine);

        Assert.False(result.IsSuccess);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Parse_UsesInvariantCulture_ForDecimalPoint()
    {
        using var _ = Arrange();

        var result = Parse("ProjectileSpeed = 0.5\nProjectileDamage = 1\nHasWeapon = true");

        Assert.True(result.IsSuccess);
        Assert.True(result.RuleSet!.TryGet("ProjectileSpeed", out var speed));
        Assert.Equal(0.5, speed.Number);
    }

    [Fact]
    public void Parse_OutOfRangeValue_IsNotParserConcern()
    {
        using var _ = Arrange();

        var result = Parse("ProjectileSpeed = 9999\nProjectileDamage = 10\nHasWeapon = true");

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void RuleSet_CanonicalText_IsSortedAndStable()
    {
        using var _ = Arrange();

        var a = Parse("HasWeapon = true\nProjectileDamage = 10\nProjectileSpeed = 5");
        var b = Parse(Valid);

        Assert.Equal(b.RuleSet!.ToCanonicalText(), a.RuleSet!.ToCanonicalText());
        Assert.Equal("SpaceBattle.Rules/1;1:19:HasWeapon1:37:boolean4:true16:ProjectileDamage1:07:integer2:1015:ProjectileSpeed1:16:number1:5", a.RuleSet.ToCanonicalText());
    }

    [Fact]
    public void RuleSet_IsIndependentOfBuilderAfterBuild()
    {
        var builder = new RuleSetBuilder().With("A", RuleValue.OfInteger(1));
        var first = builder.Build(1);
        builder.With("B", RuleValue.OfInteger(2));

        Assert.Single(first.Values);
        Assert.Equal(2, builder.Build(1).Values.Count);
    }

    [Fact]
    public void Builder_EmptyKey_Throws()
    {
        Assert.Throws<ArgumentException>(() => new RuleSetBuilder().With(" ", RuleValue.OfBoolean(true)));
    }

    [Fact]
    public void Catalog_DuplicateDefinitionAcrossSources_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new RuleCatalog(1, new IRuleDefinitionSource[] { new ProjectileRulesSource(), new ProjectileRulesSource() }));
    }

    [Fact]
    public void Catalog_NonPositiveVersion_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RuleCatalog(0, new IRuleDefinitionSource[0]));
    }

    private sealed class ShieldRulesSource : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions { get; } = new[]
        {
            new RuleDefinition("ShieldPoints", RuleKind.Integer, Required: false, Min: 0, Max: 500)
        };
    }

    [Fact]
    public void NewRuleSource_ExtendsSchema_WithoutChangingExistingCode()
    {
        using var scope = new IocFixture();
        new RulesSchemaModule(new ProjectileRulesSource(), new ShieldRulesSource()).Register();

        var withShield = Parse(Valid + "\nShieldPoints = 50");
        var withoutShield = Parse(Valid);

        Assert.True(withShield.IsSuccess);
        Assert.True(withShield.RuleSet!.TryGet("ShieldPoints", out var shield));
        Assert.Equal(50, shield.Number);
        Assert.True(withoutShield.IsSuccess);
    }

    [Fact]
    public void Schemas_AreIsolatedBetweenScopes()
    {
        using var outer = new IocFixture();
        new RulesSchemaModule().Register();

        using (var inner = new IocFixture())
        {
            new RulesSchemaModule(new ProjectileRulesSource(), new ShieldRulesSource()).Register();
            Assert.True(Parse(Valid + "\nShieldPoints = 1").IsSuccess);
        }

        Assert.False(Parse(Valid + "\nShieldPoints = 1").IsSuccess);
    }

    [Fact]
    public void Resolve_BeforeModuleRegistered_Throws()
    {
        using var scope = new IocFixture();
        Assert.Throws<KeyNotFoundException>(() => Parse(Valid));
    }

    private sealed class FakeTask : IRuleParseTask
    {
        public string? Text => "anything";
        public IRuleTextParser Parser { get; } = new StubParser();
        public ParseResult? Result { get; private set; }
        public void SetResult(ParseResult result) => Result = result;
    }

    private sealed class StubParser : IRuleTextParser
    {
        public ParseResult Parse(string? text) => ParseResult.Failure(new[] { "stub:" + text });
    }

    [Fact]
    public void ParseRulesCommand_WorksThroughNarrowInterface_WithMock()
    {
        var task = new FakeTask();
        ICommand command = new ParseRulesCommand(task);

        command.Execute();

        Assert.Equal("stub:anything", Assert.Single(task.Result!.Errors));
    }
}

public class EdgeCaseCoverageTests
{
    [Fact]
    public void RuleSetRejectsDuplicateAndBlankKeys()
    {
        KeyValuePair<string, RuleValue> rule = new("One", RuleValue.OfInteger(1));
        Assert.Throws<ArgumentException>(() => new RuleSet(1, [rule, rule]));
        Assert.Throws<ArgumentException>(() => new RuleSet(1, [new(" ", rule.Value)]));
    }
    [Fact]
    public void RuleSet_NullValues_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RuleSet(1, null!));
    }

    [Fact]
    public void RuleCatalog_NullSources_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RuleCatalog(1, null!));
    }

    [Fact]
    public void RuleCatalog_EmptyKeyInDefinition_ThrowsInvalidOperationException()
    {
        var badSource = new BadKeySource();
        Assert.Throws<InvalidOperationException>(() => new RuleCatalog(1, new[] { badSource }));
    }

    private sealed class BadKeySource : IRuleDefinitionSource
    {
        public IEnumerable<RuleDefinition> Definitions => new[]
        {
            new RuleDefinition("", RuleKind.Number, Required: true, Min: 0, Max: 100)
        };
    }
}
