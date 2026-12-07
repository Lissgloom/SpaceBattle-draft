using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class StorageSessionTransferTests : IocFixture
{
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
        var destination = source.Transfer(bytes => OnWorker(() =>
        {
            Assert.NotEqual(thread, Environment.CurrentManagedThreadId);
            Assert.False(source.TryExecuteNext());
            Assert.Throws<InvalidOperationException>(() => source.Transfer(_ => source));
            Enqueue(source, 3);
            return StorageGameSession.Restore(bytes, targetParent);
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
        Assert.Throws<InvalidOperationException>(() => source.Transfer(_ => source));
        Assert.Throws<KeyNotFoundException>(() => source.Transfer(bytes =>
        {
            Enqueue(source, 3);
            return StorageGameSession.Restore(bytes, new Scope());
        }));
        Assert.True(source.TryExecuteNext());
        Assert.Equal(7, Value(source));
        Assert.True(source.TryExecuteNext());
        Assert.Equal(10, Value(source));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[]}],\"Pending\":[]}")]
    [InlineData("{\"Profile\":\"battle-v1\",\"Generation\":8,\"Entities\":[{\"Id\":\"target\",\"Properties\":[{\"Name\":\"count\",\"Codec\":\"reference\",\"Payload\":5}]}],\"Pending\":[]}")]
    public void InvalidSnapshotsFailBeforePublishingSession(string json) =>
        Assert.Throws<InvalidDataException>(() => StorageGameSession.Restore(System.Text.Encoding.UTF8.GetBytes(json), Parent(1)));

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

    private static Scope Parent(int scale)
    {
        var scope = new Scope(IoC.Resolve<Scope>("Scopes.Current"));
        new InSeparateScopeCommand(new ActionCommand(() => IoC.Resolve<ICommand>("IoC.Register",
            "Storage.Profiles.battle-v1", _ => new Profile(scale)).Execute()), scope).Execute();
        return scope;
    }

    private sealed class Profile(int scale) : IStorageProfile
    {
        public IReadOnlyDictionary<string, string> GetProperties(string id) => id == "target"
            ? new Dictionary<string, string> { ["count"] = "int" }
            : new Dictionary<string, string> { ["link"] = "reference" };

        public void Configure() => new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>
        {
            ["Storage.Values.int"] = _ => new CounterCodec(),
            ["Storage.Values.reference"] = _ => new ReferenceCodec(),
            ["Storage.Commands.increment"] = _ => new IncrementCodec(),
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

    private sealed class IncrementCodec : IStorageCommandCodec
    {
        public ICommand Decode(JsonElement payload, IGameEntityReader entities)
        {
            var data = payload.Deserialize<Increment>()!;
            var target = (IGameItem)entities.Retrieve(data.Id).GetProperty("link");
            return new ActionCommand(() => target.SetProperty("count", (int)target.GetProperty("count") + data.Amount * IoC.Resolve<int>("Storage.Test.Scale")));
        }
    }
}