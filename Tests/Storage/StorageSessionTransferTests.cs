using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed partial class StorageSessionTransferTests : IocFixture
{
    private sealed class DataOnlyProfile : IStorageProfile
    {
        public void Configure() { }
        public IReadOnlyDictionary<string, string> GetProperties(string entityId) => new Dictionary<string, string>();
    }

    [Fact]
    public void DataOnlyProfileNeedsNoMutableRuntimeProperties()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Storage.Profiles.data", _ => new DataOnlyProfile()).Execute();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot("data", 0, [new("id", [])], []));
        var session = StorageGameSession.Restore(bytes, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Throws<KeyNotFoundException>(() => session.Entities.Retrieve("id").GetProperty("runtimeScope"));
    }

    [Fact]
    public void EntityReaderExposesOnlyReadAccess()
    {
        var retrieve = typeof(IGameEntityReader).GetMethod(nameof(IGameEntityReader.Retrieve))!;
        Assert.Equal(typeof(IReadOnlyGameItem), retrieve.ReturnType);
        Assert.Equal(5, Value(StorageGameSession.Restore(Seed(), Parent(1))));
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
        var resumed = JsonSerializer.Deserialize<StorageSnapshot>(source.Save())!;
        Assert.Equal(prefixId, resumed.Pending[0].Id);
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
    [InlineData("{\"SchemaVersion\":1,\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[{\"Name\":\"count\",\"Codec\":\"reference\",\"Payload\":5}]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[{\"Name\":\"wrong\",\"Codec\":\"int\",\"Payload\":5}]}],\"Pending\":[]}")]
    [InlineData("{\"SchemaVersion\":1,\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[]}],\"Pending\":[]}")]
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

        public void RestoreRuntimeProperties(string entityId, IGameItem item) =>
            IoC.Resolve<ICommand>("IoC.Register", "Test.Write." + entityId, _ => item).Execute();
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
            var linked = entities.Retrieve(data.Id).GetProperty("link");
            return new ActionCommand(() =>
            {
                var target = IoC.Resolve<IGameItem>("Test.Write.target");
                Assert.Same(linked, entities.Retrieve("target"));
                onExecute?.Invoke(data.Amount);
                target.SetProperty("count", (int)target.GetProperty("count") + data.Amount * IoC.Resolve<int>("Storage.Test.Scale"));
            });
        }
    }
}