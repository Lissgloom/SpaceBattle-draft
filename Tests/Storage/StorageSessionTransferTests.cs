using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class StorageSessionTransferTests : IocFixture
{
    [Theory]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{\"SchemaVersion\":2}")]
    [InlineData("{\"Profile\":\"links\",\"Generation\":-1}")]
    [InlineData("{\"Profile\":\"links\"}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[null],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"\"}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\"}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[]},{\"Id\":\"a\",\"Properties\":[]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[],\"Pending\":[null]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"00000000-0000-0000-0000-000000000000\"}]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Codec\":\"step\",\"Payload\":0}]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"11111111-1111-1111-1111-111111111111\"}]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"11111111-1111-1111-1111-111111111111\",\"Codec\":\"step\"}]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[],\"Pending\":[{\"Id\":\"11111111-1111-1111-1111-111111111111\",\"Codec\":\"step\",\"Payload\":null}]}")]
    [InlineData("{\"Profile\":\"links\",\"Profile\":\"links\",\"Entities\":[],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[null]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{}]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{\"Name\":\"p\"}]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{\"Name\":\"p\",\"Codec\":\"int\"}]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"links\",\"Entities\":[{\"Id\":\"a\",\"Properties\":[{\"Name\":\"p\",\"Codec\":\"int\",\"Payload\":1},{\"Name\":\"p\"}]}],\"Pending\":[]}")]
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
        var actor = source.Entities.Retrieve("actor");
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Throws<ArgumentException>(() => IoC.Resolve<StorageCommandLink>("Storage.CommandLink"));
            Assert.Throws<ArgumentNullException>(() => IoC.Resolve<StorageCommandLink>("Storage.CommandLink", (object)null!));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<StorageCommandLink>("Storage.CommandLink", "not a GUID"));
            actor.SetProperty("active", IoC.Resolve<StorageCommandLink>("Storage.CommandLink", queued.Id));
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
        source.Entities.Retrieve("actor").SetProperty("active", foreign);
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
            var actor = entities.Retrieve("actor");
            Assert.Same(actor.GetProperty("runtimeScope"), IoC.Resolve<Scope>("Scopes.Current"));
            actor.SetProperty("count", checked((int)actor.GetProperty("count") + 1));
        });
    }
    [Fact]
    public void SaveRestoreRebuildsReferencesAndRunsPendingCommandWithDestinationRules()
    {
        var originalScope = IoC.Resolve<Scope>("Scopes.Current");
        var source = StorageGameSession.Restore(Seed(), Parent(1));
        var restored = StorageGameSession.Restore(source.Save(), Parent(10));
        Assert.Equal(8, restored.Generation);
        Assert.NotSame(source.Scope, restored.Scope);
        Assert.NotSame(source.Entities.Retrieve("target"), restored.Entities.Retrieve("target"));
        Assert.Same(restored.Entities.Retrieve("target"), restored.Entities.Retrieve("actor").GetProperty("link"));
        Assert.True(restored.TryExecuteNext());
        Assert.False(restored.TryExecuteNext());
        Assert.Equal(25, Value(restored));
        Assert.Equal(5, Value(source));
        Assert.Same(originalScope, IoC.Resolve<Scope>("Scopes.Current"));
    }

    [Fact]
    public void TransferRestoresOnAnotherThreadAndReplaysNewCommandsAfterSavedCommands()
    {
        var source = StorageGameSession.Restore(Seed(), Parent(1));
        var targetParent = Parent(10);
        var thread = Environment.CurrentManagedThreadId;
        var destination = source.Transfer(prepare => OnWorker(() =>
        {
            Assert.NotEqual(thread, Environment.CurrentManagedThreadId);
            Assert.False(source.TryExecuteNext());
            Assert.Throws<InvalidOperationException>(() => source.Transfer(_ => { }));
            Enqueue(source, 3);
            var staged = prepare(targetParent);
            Assert.Throws<InvalidOperationException>(() => staged.TryExecuteNext());
            Assert.Throws<InvalidOperationException>(() => prepare(targetParent));
            return staged;
        }));

        Assert.False(source.TryExecuteNext());
        Assert.Throws<InvalidOperationException>(() => Enqueue(source, 4));
        Assert.True(destination.TryExecuteNext());
        Assert.Equal(25, Value(destination));
        Assert.True(destination.TryExecuteNext());
        Assert.Equal(55, Value(destination));
        Assert.False(destination.TryExecuteNext());
    }

    [Fact]
    public void RestoreFailureLeavesSourceReadyWithBothOriginalAndBufferedCommands()
    {
        var source = StorageGameSession.Restore(Seed(), Parent(1));
        Assert.Throws<InvalidOperationException>(() => source.Transfer(_ => { }));
        Assert.Throws<KeyNotFoundException>(() => source.Transfer(prepare =>
        {
            Enqueue(source, 3);
            prepare(new Scope());
        }));
        Assert.True(source.TryExecuteNext());
        Assert.Equal(7, Value(source));
        Assert.True(source.TryExecuteNext());
        Assert.Equal(10, Value(source));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedCutoverPermanentlyAbortsEvenAnEscapedDestination(bool failCallback)
    {
        var source = StorageGameSession.Restore(Seed(), Parent(1));
        var decoded = new List<int>();
        var failure = new InvalidOperationException("cutover rejected");
        var parent = Parent(10, amount =>
        {
            decoded.Add(amount);
            if (amount == 4) throw failure;
        });
        StorageGameSession escaped = null!;
        StorageCommandLink link = null!;
        Func<Scope, StorageGameSession> savedPrepare = null!;
        var prefixId = JsonSerializer.Deserialize<StorageSnapshot>(source.Save())!.Pending[0].Id;
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => source.Transfer(prepare =>
        {
            savedPrepare = prepare;
            escaped = prepare(parent);
            new InSeparateScopeCommand(new ActionCommand(() =>
                link = IoC.Resolve<StorageCommandLink>("Storage.CommandLink", prefixId)), escaped.Scope).Execute();
            Assert.Contains("Staged", Assert.Throws<InvalidOperationException>(link.Execute).Message);
            Assert.Equal(1, escaped.PendingCount);
            Enqueue(source, 3);
            Enqueue(source, 4);
            Assert.False(source.TryExecuteNext());
            if (failCallback) throw failure;
        })));

        Assert.Equal(failCallback ? new[] { 2 } : [2, 3, 4], decoded);
        Assert.Equal(0, escaped.PendingCount);
        Assert.Contains("Aborted", Assert.Throws<InvalidOperationException>(() => escaped.TryExecuteNext()).Message);
        Assert.Contains("Aborted", Assert.Throws<InvalidOperationException>(link.Execute).Message);
        Assert.Throws<InvalidOperationException>(() => escaped.Transfer(_ => { }));
        Assert.Throws<InvalidOperationException>(() => savedPrepare(parent));
        Assert.Equal(5, Value(escaped));
        Assert.Equal(3, source.PendingCount);
        Assert.True(source.TryExecuteNext());
        Assert.Equal(7, Value(source));
        Assert.True(source.TryExecuteNext());
        Assert.Equal(10, Value(source));
        Assert.True(source.TryExecuteNext());
        Assert.Equal(14, Value(source));
        Assert.False(source.TryExecuteNext());
    }

    [Fact]
    public void SourceLinkCannotExecuteDuringTransferOrAfterRetirement()
    {
        var parent = LinkParent();
        var source = EmptyLinkSession(parent);
        var queued = new StorageCommandDescriptor("step", JsonSerializer.SerializeToElement(0));
        source.Enqueue(queued);
        StorageCommandLink link = null!;
        new InSeparateScopeCommand(new ActionCommand(() =>
            link = IoC.Resolve<StorageCommandLink>("Storage.CommandLink", queued.Id)), source.Scope).Execute();
        var destination = source.Transfer(prepare =>
        {
            Assert.Throws<InvalidOperationException>(link.Execute);
            prepare(parent);
        });
        Assert.Throws<InvalidOperationException>(link.Execute);
        Assert.True(destination.TryExecuteNext());
    }

    [Theory]
    [InlineData("{\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[{\"Name\":\"count\",\"Codec\":\"reference\",\"Payload\":5}]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[{\"Name\":\"wrong\",\"Codec\":\"int\",\"Payload\":5}]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[]}],\"Pending\":[]}")]
    public void InvalidSnapshotsFailBeforePublishingSession(string json) =>
        Assert.Throws<InvalidDataException>(() => StorageGameSession.Restore(System.Text.Encoding.UTF8.GetBytes(json), Parent(1)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SnapshotAndTransferRejectReentryFromCommandsAndCodecs(bool fromCodec)
    {
        StorageGameSession? source = null;
        var attempted = 0;
        void Reenter(int amount)
        {
            if (amount != 3) return;
            attempted++;
            Assert.Contains("running command", Assert.Throws<InvalidOperationException>(() => source!.Save()).Message);
            Assert.Contains("running command", Assert.Throws<InvalidOperationException>(() =>
                source!.Transfer(_ => throw new NotSupportedException("Destination must not be prepared."))).Message);
        }

        var parent = Parent(1, fromCodec ? Reenter : null, fromCodec ? null : Reenter);
        source = StorageGameSession.Restore(Seed(), parent);
        Enqueue(source, 3);
        Enqueue(source, 4);
        Assert.True(source.TryExecuteNext());
        Assert.True(source.TryExecuteNext());
        Assert.Equal(1, attempted);
        Assert.Equal(10, Value(source));
        Assert.Equal(1, source.PendingCount);
        Assert.NotEmpty(source.Save());
        var destination = source.Transfer(prepare => prepare(Parent(1)));
        Assert.False(source.TryExecuteNext());
        Assert.True(destination.TryExecuteNext());
        Assert.Equal(14, Value(destination));
    }

    private static int Value(StorageGameSession session) => (int)session.Entities.Retrieve("target").GetProperty("count");

    private static T OnWorker<T>(Func<T> action)
    {
        var result = new TaskCompletionSource<T>();
        new Thread(() =>
        {
            try { result.SetResult(action()); }
            catch (Exception error) { result.SetException(error); }
        }) { IsBackground = true }.Start();
        return result.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
    }

    private static void Enqueue(StorageGameSession game, int amount)
    {
        using var document = JsonDocument.Parse($$"""{"Id":"actor","Amount":{{amount}}}""");
        game.Enqueue(new StorageCommandDescriptor("increment", document.RootElement));
    }

    private static byte[] Seed() => JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot("battle-v1", 8,
        [new("actor", [new("link", "reference", JsonSerializer.SerializeToElement("target"))]),
         new("target", [new("count", "int", JsonSerializer.SerializeToElement(5))])],
        [new("increment", JsonSerializer.SerializeToElement(new Increment("actor", 2)))]));

    private static Scope Parent(int scale, Action<int>? onDecode = null, Action<int>? onExecute = null)
    {
        var scope = new Scope(IoC.Resolve<Scope>("Scopes.Current"));
        new InSeparateScopeCommand(new ActionCommand(() => IoC.Resolve<ICommand>("IoC.Register",
            "Storage.Profiles.battle-v1", _ => new Profile(scale, onDecode, onExecute)).Execute()), scope).Execute();
        return scope;
    }

    private sealed class Profile(int scale, Action<int>? onDecode, Action<int>? onExecute = null) : IStorageProfile
    {
        public IReadOnlyDictionary<string, string> GetProperties(string id) => id == "target"
            ? new Dictionary<string, string> { ["count"] = "int" }
            : new Dictionary<string, string> { ["link"] = "reference" };

        public void Configure() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Storage.Values.int"] = _ => new CounterCodec(),
            ["Storage.Values.reference"] = _ => new ReferenceCodec(),
            ["Storage.Commands.increment"] = _ => new IncrementCodec(onDecode, onExecute),
            ["Storage.Test.Scale"] = _ => scale
        }).Execute();
    }

    private sealed class CounterCodec : IStorageValueCodec
    {
        public JsonElement Encode(object value, IReadOnlyDictionary<string, IGameItem> entities) => JsonSerializer.SerializeToElement((int)value);
        public object Decode(JsonElement payload, IGameEntityReader entities) => payload.GetInt32();
    }

    private sealed class ReferenceCodec : IStorageValueCodec
    {
        public JsonElement Encode(object value, IReadOnlyDictionary<string, IGameItem> entities) =>
            JsonSerializer.SerializeToElement(entities.Single(pair => ReferenceEquals(pair.Value, value)).Key);
        public object Decode(JsonElement payload, IGameEntityReader entities) => entities.Retrieve(payload.GetString()!);
    }

    private sealed record Increment(string Id, int Amount);

    private sealed class IncrementCodec(Action<int>? onDecode, Action<int>? onExecute) : IStorageCommandCodec
    {
        public ICommand Decode(JsonElement payload, IGameEntityReader entities)
        {
            var data = payload.Deserialize<Increment>()!;
            onDecode?.Invoke(data.Amount);
            var target = (IGameItem)entities.Retrieve(data.Id).GetProperty("link");
            return new ActionCommand(() =>
            {
                onExecute?.Invoke(data.Amount);
                target.SetProperty("count", (int)target.GetProperty("count") + data.Amount * IoC.Resolve<int>("Storage.Test.Scale"));
            });
        }
    }
}