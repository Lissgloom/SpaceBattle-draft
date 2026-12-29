using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class BatchReentryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BatchRejectsReentryUntilCommitOrRollback(bool fail)
    {
        var old = new GameItem();
        var data = new Dictionary<string, IGameItem> { ["first"] = old };
        var batch = new Dictionary<string, IGameItem> { ["first"] = new GameItem(), ["second"] = new GameItem() };
        var error = new InvalidOperationException("second");
        DelegateSessionEntityStore store = null!;
        var probes = 0;
        void Probe()
        {
            probes++;
            var first = Record.Exception(() => store.Retrieve("first"));
            var second = Record.Exception(() => store.Retrieve("second"));
            Assert.True(first is InvalidOperationException && second is InvalidOperationException,
                $"first={first?.GetType().Name ?? "read"}, second={second?.GetType().Name ?? "read"}");
            Assert.Throws<InvalidOperationException>(() => store.SaveBatch(batch));
            Assert.Throws<InvalidOperationException>(() => store.Save("first", old));
            Assert.Throws<InvalidOperationException>(() => store.Remove("first"));
        }
        store = new DelegateSessionEntityStore((key, value) =>
        {
            data[key] = value;
            if (key == "first") Probe();
            else if (fail) throw error;
        }, key => { data.Remove(key); Probe(); }, key => data[key]);
        if (fail)
        {
            Assert.Same(error, Assert.Throws<InvalidOperationException>(() => store.SaveBatch(batch)));
            Assert.Equal(3, probes);
            Assert.Same(old, store.Retrieve("first"));
            Assert.Throws<KeyNotFoundException>(() => store.Retrieve("second"));
            fail = false;
        }
        store.SaveBatch(batch);
        Assert.Same(batch["first"], store.Retrieve("first"));
        Assert.Same(batch["second"], store.Retrieve("second"));
        store.SaveBatch(batch);
        Assert.Same(batch["first"], store.Retrieve("first"));
    }
}
