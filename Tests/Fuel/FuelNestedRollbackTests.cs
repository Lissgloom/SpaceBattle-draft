using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FuelNestedRollbackTests : IocFixture
{
    [Theory]
    [InlineData("Fuel.Transaction.Burn")]
    [InlineData("Fuel.Transaction.Move")]
    public void CaughtStepFailureRestoresOpenJournal(string key)
    {
        FuelMovementContractTests.RegisterMove();
        foreach (var role in new[] { "Adapters.IFuelCheckable", "Adapters.IFuelBurnable" })
            IoC.Resolve<ICommand>("IoC.Register", role, a => new FuelStagingTests.ScalarFuelRole((IGameItem)a[0])).Execute();
        new RegisterIoCDependencyFuelCommand().Execute();
        var start = new Point(4, 5);
        var raw = new GameItem(new Dictionary<string, object>
        {
            ["Position"] = start, ["Fuel"] = 8, ["FuelConsumption"] = 3, ["Speed"] = 10, ["Angle"] = new Angle(2)
        });
        var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(raw.GetProperty);
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(raw.Publish);
        var item = new TransactionalGameItem(storage.Object);
        var failure = new Mock<ITransactionalOperation>();
        var error = new InvalidOperationException("abort");
        failure.Setup(x => x.Apply(It.IsAny<ITransactionContext>())).Throws(error);
        var step = IoC.Resolve<ITransactionalOperation>(key, item);
        var nested = new TransactionalMacroCommand([step, failure.Object]);
        item.ExecuteInTransaction(new ActionCommand(() =>
            Assert.Same(error, Assert.Throws<InvalidOperationException>(nested.Execute))));
        Assert.Equal(8, raw.GetProperty("Fuel"));
        Assert.Equal(start, raw.GetProperty("Position"));
        storage.Verify(x => x.SetProperty(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Once);
    }
}
