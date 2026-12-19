using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class FuelTransferTests : IocFixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TransferPublishesBothBalancesOrNeither(bool rejectRecipient)
    {
        var state = CreateState(10, 3);
        var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        var ledger = new TransactionalGameItem(storage.Object);
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(state.GetProperty);
        var rejection = new InvalidOperationException("Recipient write rejected.");
        storage.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback<IReadOnlyDictionary<string, object>>(changes =>
            {
                Assert.Equal(2, changes.Count);
                Assert.Equal(6, changes["source"]);
                Assert.Equal(7, changes["destination"]);
                Assert.Equal(10, state.GetProperty("source"));
                Assert.Equal(3, state.GetProperty("destination"));
                var observer = Task.Factory.StartNew(() =>
                {
                    Assert.Throws<InvalidOperationException>(() => ledger.SetProperty("source", 20));
                    Assert.Equal(10, ledger.GetProperty("source"));
                    Assert.Equal(3, ledger.GetProperty("destination"));
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                observer.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
                if (rejectRecipient) throw rejection;
                state.Publish(changes);
            });

        var transfer = new StagedFuelTransfer(ledger, "source", "destination", 7, 4);
        var request = new object();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IFuelTransferable", args =>
        {
            Assert.Same(request, Assert.Single(args));
            return transfer;
        }).Execute();
        new RegisterIoCDependencyFuelCommand().Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.TransferFuel"));
        var command = IoC.Resolve<ICommand>("Commands.TransferFuel", request);

        if (rejectRecipient) Assert.Same(rejection, Assert.Throws<InvalidOperationException>(command.Execute));
        else command.Execute();

        Assert.Equal(rejectRecipient ? 10 : 6, state.GetProperty("source"));
        Assert.Equal(rejectRecipient ? 3 : 7, state.GetProperty("destination"));
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Once);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(8, -1)]
    [InlineData(8, 8)]
    [InlineData(8, 4)]
    public void InvalidTransferDoesNotPublish(int donor, int recipient)
    {
        var state = CreateState(donor, recipient);
        var storage = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        storage.Setup(x => x.GetProperty(It.IsAny<string>())).Returns(state.GetProperty);
        var transfer = new StagedFuelTransfer(new TransactionalGameItem(storage.Object), "source", "destination", 7, 4);

        Assert.Throws<InvalidOperationException>(transfer.Transfer);
        storage.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Never);
        Assert.Equal(donor, state.GetProperty("source"));
        Assert.Equal(recipient, state.GetProperty("destination"));
    }

    [Fact]
    public void TransferRequiresDistinctAccountsAndValidLimits()
    {
        ArchitectureContractAssert.GameCommand<TransferFuelCommand>();
        var ledger = new TransactionalGameItem(CreateState(10, 3));
        Assert.Throws<ArgumentException>(() => new StagedFuelTransfer(ledger, "source", "source", 7, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StagedFuelTransfer(ledger, "source", "destination", -1, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StagedFuelTransfer(ledger, "source", "destination", 7, 0));
    }

    private static GameItem CreateState(int donor, int recipient) => new(new Dictionary<string, object>
    {
        ["source"] = donor,
        ["destination"] = recipient
    });
}