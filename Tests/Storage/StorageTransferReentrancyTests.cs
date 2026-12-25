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

    [Fact]
    public void FailedDecodeCannotExposeAnUncommittedEntry()
    {
        var session = Create();
        var first = Entry();
        var next = Entry();
        session.Enqueue(first);
        var nested = Entry();
        Exception? refusal = null;
        _decode = () =>
        {
            _decode = null;
            refusal = Record.Exception(() => session.Enqueue(nested));
            Assert.Throws<InvalidOperationException>(() => session.TryExecuteNext());
            Assert.Throws<InvalidOperationException>(() => session.Save());
            Assert.Throws<InvalidOperationException>(() => session.Transfer(restore => restore(Parent)));
            throw new FormatException("bad entry");
        };
        Assert.Throws<FormatException>(() => session.Enqueue(next));
        Assert.IsType<InvalidOperationException>(refusal);
        Assert.Equal(first.Id, Assert.Single(JsonSerializer.Deserialize<StorageSnapshot>(session.Save())!.Pending).Id);
        session.Enqueue(next);
        session.Enqueue(nested);
        Drain(session, first, next, nested);
    }

    [Theory]
    [InlineData("save")]
    [InlineData("publish")]
    [InlineData("update")]
    [InlineData("remove")]
    [InlineData("transaction")]
    public void PublicationRejectsReentrantWritesAndRollsBack(string operation)
    {
        var store = new InMemoryGameRepository();
        var old = new GameItem();
        store.Save("old", old);
        Action write = operation switch
        {
            "save" => () => store.Save("other", new GameItem()),
            "publish" => () => store.SaveAndPublish("other", new GameItem(), () => { }),
            "update" => () => store.Update("new", new GameItem()),
            "remove" => () => store.Remove("new"),
            _ => () => store.RunIndexTransaction(() => { })
        };
        Exception? failure = null;
        Assert.Throws<FormatException>(() => store.SaveAndPublish("new", new GameItem(), () =>
        {
            failure = Record.Exception(write);
            throw new FormatException("publish failed");
        }));
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Same(old, Assert.Single(store.CaptureIndex()).Value);
        var replacement = new GameItem();
        store.SaveAndPublish("new", replacement, () => { });
        Assert.Same(replacement, store.Retrieve("new"));
    }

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
