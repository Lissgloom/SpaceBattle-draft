using SpaceBattle.Lib.Negotiation.Validation;
using Xunit;
using SpaceBattle.Lib.Negotiation.Adapters;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Tests.Negotiation
{
    public class RuleSetAdapterTests
    {
        [Fact]
        public void GetProperty_ReturnsSchemaVersion()
        {
            var schema = new RuleSetBuilder().Build(1);
            var adapter = new RuleSetAdapter(schema);

            Assert.Equal(1, adapter.GetProperty("SchemaVersion"));
        }

        [Fact]
        public void GetProperty_ReturnsRuleValue()
        {
            var schema = new RuleSetBuilder()
                .With("ProjectileSpeed", RuleValue.OfNumber(5))
                .Build(1);
            var adapter = new RuleSetAdapter(schema);

            var value = (RuleValue)adapter.GetProperty("ProjectileSpeed");
            Assert.Equal(5, value.Number);
        }

        [Fact]
        public void GetProperty_ThrowsKeyNotFoundExceptionForUnknownKey()
        {
            var schema = new RuleSetBuilder().Build(1);
            var adapter = new RuleSetAdapter(schema);

            Assert.Throws<KeyNotFoundException>(() => adapter.GetProperty("UnknownKey"));
        }

        [Fact]
        public void AdapterExposesOnlyReadOnlyContract()
        {
            var schema = new RuleSetBuilder().Build(1);
            SpaceBattle.Lib.IReadOnlyGameItem adapter = new RuleSetAdapter(schema);
            Assert.Equal(1, adapter.GetProperty("SchemaVersion"));
            Assert.IsNotAssignableFrom<SpaceBattle.Lib.IGameItem>(adapter);
        }
    }
}
