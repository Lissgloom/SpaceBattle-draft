using System.Text.Json;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class StorageTransferReentrancyTests : IocFixture, IStorageProfile, IStorageCommandCodec
{
    private Action? _capture;
    private Action? _decode;
    private readonly List<Guid> _executed = new();
    private static Scope Parent => IoC.Resolve<Scope>("Scopes.Current");

    public StorageTransferReentrancyTests()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Storage.Profiles.test", _ => this).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Storage.Commands.record", _ => this).Execute();
    }

    void IStorageProfile.Configure() { }

    public IReadOnlyDictionary<string, string> GetProperties(string entityId)
    {
        _capture?.Invoke();
        return new Dictionary<string, string>();
    }

    public ICommand Decode(JsonElement payload, IGameEntityReader entities)
    {
        _decode?.Invoke();
        return new ActionCommand(() => _executed.Add(payload.GetGuid()));
    }

    private static StorageCommandDescriptor Entry()
    {
        var id = Guid.NewGuid();
        return new("record", JsonSerializer.SerializeToElement(id)) { Id = id };
    }

    private StorageGameSession Create() => StorageGameSession.Restore(
        JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot("test", 0, [new("item", [])], [])), Parent);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CaptureRejectsQueueChanges(bool enqueue)
    {
        var source = Create();
        var first = Entry();
        source.Enqueue(first);
        _capture = () =>
        {
            _capture = null;
            if (enqueue) source.Enqueue(Entry());
            else source.TryExecuteNext();
        };
        Assert.Throws<InvalidOperationException>(() => source.Transfer(prepare => prepare(Parent)));
        Assert.Empty(_executed);
        var next = Entry();
        source.Enqueue(next);
        var target = source.Transfer(prepare => prepare(Parent));
        Assert.False(source.TryExecuteNext());
        Drain(target, first, next);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TailCannotChangeDuringDecode(bool abort)
    {
        var source = Create();
        var first = Entry();
        var second = Entry();
        var third = Entry();
        source.Enqueue(first);
        StorageGameSession? target = null;
        var error = Record.Exception(() => source.Transfer(prepare =>
        {
            source.Enqueue(second);
            Assert.Equal(2, JsonSerializer.Deserialize<StorageSnapshot>(source.Save())!.Pending.Length);
            Assert.False(source.TryExecuteNext());
            target = prepare(Parent);
            source.Enqueue(third);
            _decode = () =>
            {
                _decode = null;
                Assert.Throws<InvalidOperationException>(() => source.TryExecuteNext());
                if (abort) source.Enqueue(Entry());
                else Assert.Throws<InvalidOperationException>(() => source.Enqueue(Entry()));
            };
        }));
        Assert.Null(_decode);
        if (abort)
        {
            Assert.IsType<InvalidOperationException>(error);
            Assert.Throws<InvalidOperationException>(() => target!.TryExecuteNext());
            var fourth = Entry();
            source.Enqueue(fourth);
            Drain(source, first, second, third, fourth);
        }
        else
        {
            Assert.Null(error);
            Assert.False(source.TryExecuteNext());
            Drain(target!, first, second, third);
        }
    }

    private void Drain(StorageGameSession owner, params StorageCommandDescriptor[] entries)
    {
        foreach (var entry in entries) Assert.True(owner.TryExecuteNext());
        Assert.False(owner.TryExecuteNext());
        Assert.Equal(entries.Select(e => e.Id), _executed);
    }

    [Theory]
    [InlineData("Generation")]
    [InlineData("SchemaVersion")]
    public void BothHeaderFieldsAreRequired(string missing)
    {
        var model = JsonSerializer.SerializeToNode(new StorageSnapshot("test", 0, [], []))!.AsObject();
        model.Remove(missing);
        Assert.Throws<FormatException>(() => StorageGameSession.Restore(JsonSerializer.SerializeToUtf8Bytes(model), Parent));
    }

    [Fact]
    public void ExplicitZeroGenerationIsValid()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { Profile = "test", generation = 0, schemaVersion = 1,
            Entities = Array.Empty<object>(), Pending = Array.Empty<object>() });
        Assert.Equal(0, StorageGameSession.Restore(bytes, Parent).Generation);
    }
}
