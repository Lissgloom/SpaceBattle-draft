using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed partial class StorageSessionTransferTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestoredFifoRejectsDirectAndMutualCycles(bool mutual)
    {
        var first = Guid.NewGuid();
        var second = mutual ? Guid.NewGuid() : first;
        var pending = new List<StorageCommandDescriptor>
        {
            new("invoke", JsonSerializer.SerializeToElement(second)) { Id = first }
        };
        if (mutual) pending.Add(new("invoke", JsonSerializer.SerializeToElement(first)) { Id = second });
        var seed = new StorageSnapshot("links", 8, [], pending.ToArray());
        var session = StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(seed), LinkParent());
        Assert.NotEmpty(session.Save());
        Assert.Equal("Cyclic command link execution detected",
            Assert.Throws<InvalidOperationException>(() => session.TryExecuteNext()).Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RecursiveLinkExecutionStopsAtFirstRepeatedId(bool mutual)
    {
        var parent = LinkParent();
        var codec = new BoundedLinkCodec();
        new InSeparateScopeCommand(new ActionCommand(() =>
            IoC.Resolve<ICommand>("IoC.Register", "Storage.Commands.bounded", _ => codec).Execute()), parent).Execute();
        var first = Guid.NewGuid();
        var second = mutual ? Guid.NewGuid() : first;
        var pending = new List<StorageCommandDescriptor>
        {
            new("bounded", JsonSerializer.SerializeToElement(second)) { Id = first }
        };
        if (mutual) pending.Add(new("invoke", JsonSerializer.SerializeToElement(first)) { Id = second });
        var seed = new StorageSnapshot("links", 8,
            [new("actor", [new("active", "command-link", JsonSerializer.SerializeToElement(first))])], pending.ToArray());
        var session = StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(seed), parent);
        var link = Assert.IsType<StorageCommandLink>(session.Entities.Retrieve("actor").GetProperty("active"));
        Assert.Equal("Cyclic command link execution detected", Assert.Throws<InvalidOperationException>(link.Execute).Message);
        Assert.Equal(1, codec.Calls);
        codec.Recurse = false;
        link.Execute();
        link.Execute();
        Assert.Equal(3, codec.Calls);
    }

    private sealed class BoundedLinkCodec : IStorageCommandCodec
    {
        public bool Recurse { get; set; } = true;
        public int Calls { get; private set; }

        public ICommand Decode(JsonElement payload, IGameEntityReader entities)
        {
            var target = IoC.Resolve<StorageCommandLink>("Storage.CommandLink", payload.GetGuid());
            return new ActionCommand(() =>
            {
                if (++Calls > 3) throw new ApplicationException("Unbounded recursion");
                if (Recurse) target.Execute();
            });
        }
    }
}
