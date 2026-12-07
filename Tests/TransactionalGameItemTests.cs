using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class TransactionalGameItemTests
{
    [Fact]
    public void RootCommitPublishesStagedPropertiesAndPreservesUntouchedKeys()
    {
        var basic = new GameItem();
        var item = new TransactionalGameItem(basic);
        item.SetProperty("fuel", 5);
        item.SetProperty("untouched", 9);
        using var tx = item.BeginTransaction();
        item.SetProperty("fuel", 3);
        item.SetProperty("position", 1);
        Assert.Equal(3, item.GetProperty("fuel"));
        Assert.Equal(9, item.GetProperty("untouched"));
        Assert.Equal(5, basic.GetProperty("fuel"));
        Assert.Throws<KeyNotFoundException>(() => basic.GetProperty("position"));
        tx.Commit();
        Assert.Equal(3, basic.GetProperty("fuel"));
        Assert.Equal(1, basic.GetProperty("position"));
        Assert.Equal(9, basic.GetProperty("untouched"));
        Assert.Throws<InvalidOperationException>(tx.Commit);
        Assert.Throws<InvalidOperationException>(tx.Rollback);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NestedCommitAndRollbackAreOrderedAndDoNotEscapeTheRoot(bool commitChild)
    {
        var basic = new GameItem(new Dictionary<string, object> { ["value"] = 1 });
        var item = new TransactionalGameItem(basic);
        using var parent = item.BeginTransaction();
        item.SetProperty("value", 2);
        using var child = item.BeginTransaction();
        Assert.True(child.Id > parent.Id);
        Assert.Equal(2, item.GetProperty("value"));
        item.SetProperty("value", 3);
        Assert.Throws<InvalidOperationException>(parent.Commit);
        Assert.Throws<InvalidOperationException>(parent.Rollback);
        if (commitChild) child.Commit(); else child.Rollback();
        Assert.Equal(commitChild ? 3 : 2, item.GetProperty("value"));
        Assert.Equal(1, basic.GetProperty("value"));
        if (commitChild) parent.Rollback(); else parent.Commit();
        Assert.Equal(commitChild ? 1 : 2, basic.GetProperty("value"));
    }

    [Fact]
    public void CommandBoundaryCombinesCompensationsWithStagingAndDiscardsOnFailure()
    {
        var basic = new GameItem();
        basic.SetProperty("value", 1);
        var item = new TransactionalGameItem(basic);
        var unrelated = 0;
        var failure = new InvalidOperationException("late stage");
        var command = new TransactionalMacroCommand([new Operation(tx =>
        {
            tx.OnRollback(() => unrelated = 0);
            unrelated = 1;
            item.SetProperty("value", 2);
            Assert.Equal(1, basic.GetProperty("value"));
            throw failure;
        })]);
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(command)));
        Assert.Equal(0, unrelated);
        Assert.Equal(1, item.GetProperty("value"));
        item.ExecuteInTransaction(new ActionCommand(() => item.SetProperty("value", 3)));
        Assert.Equal(3, basic.GetProperty("value"));
    }

    [Fact]
    public void GeneralItemReceivesNoWritesBeforeCommitAndFailedSetterClosesFrame()
    {
        var original = new Mock<IGameItem>(MockBehavior.Strict);
        var item = new TransactionalGameItem(original.Object);
        using (item.BeginTransaction()) item.SetProperty("discarded", 6);
        original.VerifyNoOtherCalls();
        original.Setup(x => x.SetProperty("data", 7));
        item.ExecuteInTransaction(new ActionCommand(() => item.SetProperty("data", 7)));
        original.Verify(x => x.SetProperty("data", 7), Times.Once);
        var error = new InvalidOperationException();
        original.Setup(x => x.SetProperty("bad", 1)).Throws(error);
        using var tx = item.BeginTransaction();
        item.SetProperty("bad", 1);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(tx.Commit));
        Assert.Throws<InvalidOperationException>(tx.Rollback);
        original.Setup(x => x.GetProperty("bad")).Returns(0);
        Assert.Equal(0, item.GetProperty("bad"));
    }

    [Fact]
    public void RejectsNullArgumentsAndAuditsAllProductionTypes()
    {
        Assert.Throws<ArgumentNullException>(() => new TransactionalGameItem(null!));
        var item = new TransactionalGameItem(new GameItem());
        Assert.Throws<ArgumentNullException>(() => item.ExecuteInTransaction(null!));
        Assert.Throws<ArgumentNullException>(() => item.GetProperty(null!));
        Assert.Throws<ArgumentNullException>(() => item.SetProperty(null!, 1));
        Assert.Throws<ArgumentNullException>(() => item.SetProperty("valid", null!));
        ArchitectureContractAssert.NoGlobalMutableState(typeof(IGameItem).Assembly);
        Assert.True(ArchitectureContractAssert.IsForbiddenTypeName("Backpack`1"));
        Assert.True(ArchitectureContractAssert.IsForbiddenTypeName("IIoc"));
        Assert.False(ArchitectureContractAssert.IsForbiddenTypeName("ProjectileRegistry"));
    }

    private sealed class Operation(Action<ITransactionContext> apply) : ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction) => apply(transaction);
    }
}