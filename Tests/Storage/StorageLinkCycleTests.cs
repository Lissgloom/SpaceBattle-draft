using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed partial class StorageSessionTransferTests
{
    [Fact]
    public void Boundary11_KeepHeadOnReentry()
    {
        var parent = LinkParent();
        StorageGameSession session = null!;
        var completed = 0;
        var codec = new ReentryCodec(() =>
        {
            Assert.False(session.TryExecuteNext());
            completed++;
        });
        new InSeparateScopeCommand(new ActionCommand(() =>
            IoC.Resolve<ICommand>("IoC.Register", "Storage.Commands.reenter", _ => codec).Execute()), parent).Execute();
        var head = new StorageCommandDescriptor("reenter", JsonSerializer.SerializeToElement(0));
        var seed = new StorageSnapshot("links", 8,
            [new("actor", [new("active", "command-link", JsonSerializer.SerializeToElement(head.Id))])], [head]);
        session = StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(seed), parent);
        var link = Assert.IsType<StorageCommandLink>(session.Entities.Retrieve("actor").GetProperty("active"));

        Assert.Throws<InvalidOperationException>(link.Execute);
        Assert.Equal(1, session.PendingCount);
        Assert.Same(link, session.Entities.Retrieve("actor").GetProperty("active"));
        Assert.Equal(0, completed);
        session = StorageGameSession.Restore(session.Save(), parent);
        Assert.Equal(head.Id, Assert.IsType<StorageCommandLink>(session.Entities.Retrieve("actor").GetProperty("active")).Id);
        Assert.True(session.TryExecuteNext());
        Assert.Equal(1, completed);
        Assert.Equal(0, session.PendingCount);
    }

    private sealed class ReentryCodec(Action execute) : IStorageCommandCodec
    {
        public ICommand Decode(JsonElement payload, IGameEntityReader entities) => new ActionCommand(execute);
    }

    [Fact]
    public void Boundary11_RejectOrRoundTrip()
    {
        var parent = LinkParent();
        var session = EmptyLinkSession(parent);
        var entry = new StorageCommandDescriptor("step", JsonElement.Parse("""{"v":1,"v":2}"""));
        Assert.Throws<FormatException>(() => session.Enqueue(entry));
        Assert.Equal(0, session.PendingCount);

        session.Enqueue(entry with { Payload = JsonElement.Parse("""{"v":1}""") });
        var restored = StorageGameSession.Restore(session.Save(), parent);
        Assert.True(restored.TryExecuteNext());
        Assert.Equal(1, restored.Entities.Retrieve("actor").GetProperty("count"));
        Assert.False(restored.TryExecuteNext());
    }

    [Fact]
    public void SaveRejectsDuplicatePropertiesFromValueCodec()
    {
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var profile = new JsonValueProfile();
        IoC.Resolve<ICommand>("IoC.Register", "Storage.Profiles.json", _ => profile).Execute();
        var seed = new StorageSnapshot("json", 0, [new("actor", [new("data", "json", JsonElement.Parse("1"))])], []);
        var session = StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(seed), parent);
        profile.Encoded = JsonElement.Parse("""[{"v":1,"v":2}]""");
        Assert.Throws<FormatException>(() => session.Save());

        profile.Encoded = JsonElement.Parse("2");
        var restored = StorageGameSession.Restore(session.Save(), parent);
        Assert.Equal(2, restored.Entities.Retrieve("actor").GetProperty("data"));
    }

    private sealed class JsonValueProfile : IStorageProfile, IStorageValueCodec
    {
        public JsonElement Encoded { get; set; }
        public void Configure() => IoC.Resolve<ICommand>("IoC.Register", "Storage.Values.json", _ => this).Execute();
        public IReadOnlyDictionary<string, string> GetProperties(string entityId) => new Dictionary<string, string> { ["data"] = "json" };
        public JsonElement Encode(object value, IReadOnlyDictionary<string, IGameItem> entities) => Encoded;
        public object Decode(JsonElement payload, IGameEntityReader entities) => payload.GetInt32();
    }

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
