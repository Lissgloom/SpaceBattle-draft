using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed partial class StorageSessionTransferTests : IocFixture
{
    [Theory]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{\"Generation\":0,\"SchemaVersion\":2}")]
    [InlineData("{\"SchemaVersion\":1,\"Profile\":\"links\",\"Generation\":-1}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\"}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[null],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"\"}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\"}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[]},{\"Id\":\"a\",\"Properties\":[]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[],\"Pending\":[null]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"00000000-0000-0000-0000-000000000000\"}]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Codec\":\"step\",\"Payload\":0}]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"11111111-1111-1111-1111-111111111111\"}]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"11111111-1111-1111-1111-111111111111\",\"Codec\":\"step\"}]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"11111111-1111-1111-1111-111111111111\",\"Codec\":\"step\",\"Payload\":null}]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Profile\":\"links\",\"Entities\":[],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[null]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{}]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{\"Name\":\"p\"}]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{\"Name\":\"p\",\"Codec\":\"int\"}]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Generation\":0,\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{\"Name\":\"p\",\"Codec\":\"int\",\"Payload\":1},{\"Name\":\"p\"}]}],\"Pending\":[]}")]
    public void InvalidEnvelopeNeverResolvesProfile(string json)
    {
        var parent = new Scope();
        new InSeparateScopeCommand(new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Storage.Profiles.links"] = _ => throw new InvalidOperationException("Profile must not be resolved.")
        }), parent).Execute();
        Assert.Throws<FormatException>(() => StorageGameSession.Restore(System.Text.Encoding.UTF8.GetBytes(json), parent));
    }

    [Theory]
    [InlineData("duplicate-fifo")]
    [InlineData("property-link")]
    [InlineData("command-link")]
    public void InvalidFifoReferencesLeaveExistingDestinationUntouched(string mutation)
    {
        var parent = LinkParent();
        parent.Freeze();
        var existing = EmptyLinkSession(parent);
        var previous = IoC.Resolve<Scope>("Scopes.Current");
        var item = existing.Entities.Retrieve("actor");
        var command = new StorageCommandDescriptor("step", JsonSerializer.SerializeToElement(0));
        var missing = JsonSerializer.SerializeToElement(Guid.NewGuid());
        var property = new StorageEncodedProperty("active", "command-link", JsonSerializer.SerializeToElement<object?>(null));
        var pending = new[] { command };
        if (mutation == "duplicate-fifo") pending = [command, command];
        if (mutation == "property-link") property = property with { Payload = missing };
        if (mutation == "command-link") pending = [command, new("invoke", missing)];
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot("links", 8, [new("actor", [property])], pending));
        Assert.Throws<FormatException>(() => StorageGameSession.Restore(bytes, parent));
        Assert.Same(previous, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Same(item, existing.Entities.Retrieve("actor"));
        Assert.Equal(0, item.GetProperty("count"));
        Assert.False(existing.TryExecuteNext());
    }

    [Fact]
    public void QueuedLinkRoundTripsAndExecutedLinkRequiresDetachment()
    {
        var parent = LinkParent();
        var originalScope = IoC.Resolve<Scope>("Scopes.Current");
        var source = EmptyLinkSession(parent);
        var queued = new StorageCommandDescriptor("step", JsonSerializer.SerializeToElement(0));
        Assert.Throws<ArgumentException>(() => source.Enqueue(queued with { Id = Guid.Empty }));
        Assert.Throws<ArgumentException>(() => source.Enqueue(queued with { Payload = default }));
        Assert.Throws<ArgumentException>(() => source.Enqueue(queued with { Payload = JsonSerializer.SerializeToElement<object?>(null) }));
        source.Enqueue(queued);
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Throws<ArgumentException>(() => IoC.Resolve<StorageCommandLink>("Storage.CommandLink"));
            Assert.Throws<ArgumentNullException>(() => IoC.Resolve<StorageCommandLink>("Storage.CommandLink", (object)null!));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<StorageCommandLink>("Storage.CommandLink", "not a GUID"));
            IoC.Resolve<IGameItem>("Test.Actor").SetProperty("active", IoC.Resolve<StorageCommandLink>("Storage.CommandLink", queued.Id));
        }), source.Scope).Execute();

        var restored = StorageGameSession.Restore(source.Save(), parent);
        Assert.NotSame(source.Scope, restored.Scope);
        var restoredActor = restored.Entities.Retrieve("actor");
        Assert.Equal(queued.Id, Assert.IsType<StorageCommandLink>(restoredActor.GetProperty("active")).Id);
        Assert.True(restored.TryExecuteNext());
        Assert.Equal(1, restoredActor.GetProperty("count"));
        Assert.Contains(queued.Id.ToString(), Assert.Throws<InvalidOperationException>(() => restored.Save()).Message);
        Assert.Throws<ArgumentNullException>(() => restored.DetachCommandLink("actor", null!));
        Assert.Throws<ArgumentNullException>(() => restored.DetachCommandLink(null!, "active"));
        restored.DetachCommandLink("actor", "active");
        var detached = StorageGameSession.Restore(restored.Save(), parent);
        Assert.IsType<StorageDetachedCommandReference>(detached.Entities.Retrieve("actor").GetProperty("active"));
        Assert.False(detached.TryExecuteNext());
        Assert.Same(originalScope, IoC.Resolve<Scope>("Scopes.Current"));
    }

    [Fact]
    public void RejectsForeignLinkAndPendingCommandDependingOnDequeuedEntry()
    {
        var parent = LinkParent();
        var source = EmptyLinkSession(parent);
        var other = EmptyLinkSession(parent);
        var otherEntry = new StorageCommandDescriptor("step", JsonSerializer.SerializeToElement(0));
        other.Enqueue(otherEntry);
        StorageCommandLink foreign = null!;
        new InSeparateScopeCommand(new ActionCommand(() =>
            foreign = IoC.Resolve<StorageCommandLink>("Storage.CommandLink", otherEntry.Id)), other.Scope).Execute();
        new InSeparateScopeCommand(new ActionCommand(() =>
            IoC.Resolve<IGameItem>("Test.Actor").SetProperty("active", foreign)), source.Scope).Execute();
        Assert.Contains(foreign.Id.ToString(), Assert.Throws<InvalidOperationException>(() => source.Save()).Message);
        source.DetachCommandLink("actor", "active");
        var queued = new StorageCommandDescriptor("step", JsonSerializer.SerializeToElement(0));
        source.Enqueue(queued);
        source.Enqueue(new("invoke", JsonSerializer.SerializeToElement(queued.Id)));
        Assert.True(source.TryExecuteNext());
        Assert.Contains(queued.Id.ToString(), Assert.Throws<InvalidOperationException>(() => source.Save()).Message);
        Assert.True(source.TryExecuteNext());
        Assert.Empty(JsonSerializer.Deserialize<StorageSnapshot>(source.Save())!.Pending);
    }

    [Fact]
    public void DetachmentValidatesCodecAndSessionOwnership()
    {
        var parent = LinkParent();
        var source = EmptyLinkSession(parent);
        source.Transfer(prepare =>
        {
            Assert.Throws<InvalidOperationException>(() => source.DetachCommandLink("actor", "active"));
            prepare(parent);
        });
        Assert.Throws<InvalidOperationException>(() => source.DetachCommandLink("actor", "active"));
        var other = StorageGameSession.Restore(Seed(), Parent(1));
        Assert.Throws<InvalidOperationException>(() => other.DetachCommandLink("target", "count"));
        Assert.Throws<ArgumentNullException>(() => other.Enqueue(null!));
        Assert.Throws<ArgumentNullException>(() => new StorageCommandLinkCodec().Encode(null!, new Dictionary<string, IGameItem>()));
    }

    private static StorageGameSession EmptyLinkSession(Scope parent) => StorageGameSession.Restore(
        JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot("links", 8,
            [new("actor", [new("active", "command-link", JsonSerializer.SerializeToElement<object?>(null))])], [])), parent);

    private static Scope LinkParent()
    {
        var parent = Parent(10);
        new InSeparateScopeCommand(new ActionCommand(() => IoC.Resolve<ICommand>("IoC.Register", "Storage.Profiles.links", _ => new LinkProfile()).Execute()), parent).Execute();
        return parent;
    }

    [Fact]
    public void RestoresRuntimeScopeAndSharedForwardCommandLink()
    {
        var first = Guid.NewGuid(); var second = Guid.NewGuid();
        var parent = LinkParent();
        var seed = new StorageSnapshot("links", 8, [new("actor", [new("active", "command-link", JsonSerializer.SerializeToElement(second))])],
            [new("invoke", JsonSerializer.SerializeToElement(second)) { Id = first }, new("step", JsonSerializer.SerializeToElement(0)) { Id = second }]);
        var source = StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(seed), parent);
        var invalid = seed with { Pending = [seed.Pending[0] with { Codec = "premature" }, seed.Pending[1]] };
        Assert.Throws<InvalidOperationException>(() => StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(invalid), parent));
        var bytes = source.Save();
        Assert.DoesNotContain("runtimeScope", System.Text.Encoding.UTF8.GetString(bytes));
        var restored = StorageGameSession.Restore(bytes, parent);
        var actor = restored.Entities.Retrieve("actor");
        Assert.Same(restored.Scope, actor.GetProperty("runtimeScope"));
        Assert.NotSame(source.Scope, restored.Scope);
        var link = Assert.IsType<StorageCommandLink>(actor.GetProperty("active"));
        Assert.Equal(second, link.Id);
        Assert.NotSame(source.Entities.Retrieve("actor").GetProperty("active"), link);
        var caller = IoC.Resolve<Scope>("Scopes.Current");
        link.Execute();
        Assert.Same(caller, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Equal(2, restored.PendingCount);
        Assert.Equal(1, actor.GetProperty("count"));
        Assert.True(restored.TryExecuteNext());
        Assert.Equal(2, actor.GetProperty("count"));
        Assert.True(restored.TryExecuteNext());
        Assert.Equal(3, actor.GetProperty("count"));
        Assert.Throws<KeyNotFoundException>(() => restored.Enqueue(new("invoke", JsonSerializer.SerializeToElement(second))));
    }

    private sealed class LinkProfile : IStorageProfile
    {
        public IReadOnlyDictionary<string, string> GetProperties(string entityId) => new Dictionary<string, string> { ["active"] = "command-link" };
        public void Configure() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Storage.Values.command-link"] = _ => new StorageCommandLinkCodec(),
            ["Storage.Commands.invoke"] = _ => new LinkCodec(),
            ["Storage.Commands.premature"] = _ => new LinkCodec(true),
            ["Storage.Commands.step"] = _ => new StepCodec()
        }).Execute();
        public void RestoreRuntimeProperties(string entityId, IGameItem item)
        {
            IoC.Resolve<ICommand>("IoC.Register", "Test.Actor", _ => item).Execute();
            item.SetProperty("runtimeScope", IoC.Resolve<Scope>("Scopes.Current"));
            item.SetProperty("count", 0);
        }
    }

    private sealed class LinkCodec(bool premature = false) : IStorageCommandCodec
    {
        public ICommand Decode(JsonElement payload, IGameEntityReader entities)
        {
            var link = IoC.Resolve<StorageCommandLink>("Storage.CommandLink", payload.GetGuid());
            if (premature) link.Execute();
            return link;
        }
    }

    private sealed class StepCodec : IStorageCommandCodec
    {
        public ICommand Decode(JsonElement payload, IGameEntityReader entities) => new ActionCommand(() =>
        {
            var actor = IoC.Resolve<IGameItem>("Test.Actor");
            Assert.Same(actor.GetProperty("runtimeScope"), IoC.Resolve<Scope>("Scopes.Current"));
            actor.SetProperty("count", checked((int)actor.GetProperty("count") + 1));
        });
    }
}
