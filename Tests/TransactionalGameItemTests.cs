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
    public void ReturningWithOpenDescendantsCompensatesWithoutPublishing()
    {
        var basic = new GameItem(new Dictionary<string, object> { ["value"] = 1 });
        var atomic = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        atomic.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback((IReadOnlyDictionary<string, object> changes) => basic.Publish(changes));
        var item = new TransactionalGameItem(atomic.Object);
        var order = new List<int>();
        IGameItemTransaction child = null!;
        IGameItemTransaction grandchild = null!;
        var command = new TransactionalMacroCommand([new Operation(context =>
        {
            context.OnRollback(() => order.Add(1));
            context.OnRollback(() => order.Add(2));
            child = item.BeginTransaction();
            grandchild = item.BeginTransaction();
            item.SetProperty("value", 2);
        })]);

        Assert.Contains("nested transaction", Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(command)).Message);
        Assert.Equal([2, 1], order);
        atomic.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Never);
        Assert.Equal(1, basic.GetProperty("value"));
        child.Dispose();
        grandchild.Dispose();
        item.ExecuteInTransaction(new ActionCommand(() => item.SetProperty("value", 3)));
        Assert.Equal(3, basic.GetProperty("value"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThrowingWithOpenDescendantsPreservesOriginalAndCompensationErrors(bool failCompensation)
    {
        var basic = new GameItem(new Dictionary<string, object> { ["value"] = 1 });
        var item = new TransactionalGameItem(basic);
        var original = new InvalidOperationException("operation");
        var compensation = new NotSupportedException("compensation");
        var command = new TransactionalMacroCommand([new Operation(context =>
        {
            context.OnRollback(() =>
            {
                item.BeginTransaction();
                item.SetProperty("value", 3);
                if (failCompensation) throw compensation;
            });
            item.BeginTransaction();
            item.SetProperty("value", 2);
            throw original;
        })]);

        if (failCompensation)
            Assert.Collection(Assert.Throws<AggregateException>(() => item.ExecuteInTransaction(command)).InnerExceptions,
                error => Assert.Same(original, error), error => Assert.Same(compensation, error));
        else
            Assert.Same(original, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(command)));
        Assert.Equal(1, basic.GetProperty("value"));
        item.ExecuteInTransaction(new ActionCommand(() => item.SetProperty("value", 4)));
        Assert.Equal(4, basic.GetProperty("value"));
    }

    [Fact]
    public void FailedAtomicPublicationLeavesAllPropertiesUnchangedAndClosesFrame()
    {
        var original = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        var basic = new GameItem(new Dictionary<string, object> { ["propA"] = 1, ["propB"] = 2, ["propC"] = 3 });
        original.Setup(x => x.GetProperty(It.IsAny<string>())).Returns((string key) => basic.GetProperty(key));
        var item = new TransactionalGameItem(original.Object);
        using (item.BeginTransaction()) item.SetProperty("discarded", 6);
        original.VerifyNoOtherCalls();
        var error = new InvalidOperationException();
        IReadOnlyDictionary<string, object>? pending = null;
        original.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback((IReadOnlyDictionary<string, object> changes) => pending = changes).Throws(error);
        using var tx = item.BeginTransaction();
        item.SetProperty("propA", 4);
        item.SetProperty("propB", 5);
        item.SetProperty("propC", 6);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(tx.Commit));
        Assert.Throws<InvalidOperationException>(tx.Rollback);
        Assert.Equal(1, item.GetProperty("propA"));
        Assert.Equal(2, item.GetProperty("propB"));
        Assert.Equal(3, item.GetProperty("propC"));
        Assert.NotNull(pending);
        Assert.Equal(3, pending.Count);
        Assert.Equal(4, pending["propA"]);
        Assert.Equal(5, pending["propB"]);
        Assert.Equal(6, pending["propC"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedCommitCompensatesNestedOperationsAndPreservesAllErrors(bool failRollback)
    {
        var original = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        var commit = new InvalidOperationException("commit");
        var rollback = new NotSupportedException("rollback");
        var order = new List<int>();
        original.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback((IReadOnlyDictionary<string, object> changes) =>
            {
                Assert.Equal(42, changes["x"]);
                order.Add(3);
            }).Throws(commit);
        var item = new TransactionalGameItem(original.Object);
        var plan = new MacroCommand([new TransactionalMacroCommand([new Operation(context =>
        {
            order.Add(1);
            context.OnRollback(() => order.Add(-1));
            context.OnRollback(() =>
            {
                order.Add(-2);
                if (failRollback) throw rollback;
            });
        })]), new ActionCommand(() => { order.Add(2); item.SetProperty("x", 42); })]);

        if (failRollback)
            Assert.Equal(new Exception[] { commit, rollback },
                Assert.Throws<AggregateException>(() => item.ExecuteInTransaction(plan)).InnerExceptions);
        else
            Assert.Same(commit, Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(plan)));
        Assert.Equal([1, 2, 3, -2, -1], order);

        using var frame = item.BeginTransaction();
        Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(plan));
    }

    [Fact]
    public async Task ConcurrentReaderSeesCommittedStateAndCannotJoinAnOwnedTransaction()
    {
        var item = new TransactionalGameItem(new GameItem(new Dictionary<string, object> { ["value"] = 1 }));
        using var staged = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(10);
        var worker = Task.Run(() => item.ExecuteInTransaction(new ActionCommand(() =>
        {
            item.SetProperty("value", 2);
            staged.Set();
            Assert.True(release.Wait(timeout));
            Assert.Equal(2, item.GetProperty("value"));
        })));

        try
        {
            Assert.True(staged.Wait(timeout));
            Assert.Equal(1, item.GetProperty("value"));
            Assert.Throws<InvalidOperationException>(() => item.BeginTransaction());
            Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(new ActionCommand(() => item.SetProperty("value", 3))));
            Assert.Throws<InvalidOperationException>(() => item.SetProperty("value", 3));
        }
        finally
        {
            release.Set();
            await worker.WaitAsync(timeout);
        }
        Assert.Equal(2, item.GetProperty("value"));
    }

    [Fact]
    public void CompositionRequiresAnActiveWritableFrame()
    {
        var item = new TransactionalGameItem(new GameItem());
        var require = typeof(TransactionalGameItem).GetMethod("RequireWritableTransaction",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var check = require.CreateDelegate<Action>(item);
        Assert.Throws<InvalidOperationException>(check);
        using (item.BeginTransaction()) check();
        Assert.Throws<InvalidOperationException>(check);
    }

    [Fact]
    public void PublicationRejectsReentryWithoutLosingTheFrame()
    {
        var basic = new GameItem(new Dictionary<string, object> { ["value"] = 1 });
        var atomic = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        var item = new TransactionalGameItem(atomic.Object);
        using var frame = item.BeginTransaction();
        item.SetProperty("value", 2);
        atomic.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>())).Callback(
            (IReadOnlyDictionary<string, object> changes) =>
            {
                Assert.Equal(1, basic.GetProperty("value"));
                Assert.Equal(2, item.GetProperty("value"));
                Assert.Throws<InvalidOperationException>(() => item.SetProperty("value", 3));
                Assert.Throws<InvalidOperationException>(() => item.BeginTransaction());
                Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(new EmptyCommand()));
                Assert.Throws<InvalidOperationException>(frame.Dispose);
                basic.Publish(changes);
            });
        frame.Commit();
        Assert.Equal(2, basic.GetProperty("value"));
        atomic.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>())).Callback(
            (IReadOnlyDictionary<string, object> changes) => basic.Publish(changes));
        item.ExecuteInTransaction(new ActionCommand(() => item.SetProperty("value", 4)));
        Assert.Equal(4, basic.GetProperty("value"));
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