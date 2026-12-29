using SpaceBattle.Lib;
using System.Text.Json;
using Xunit;

namespace SpaceBattle.Tests;

public sealed partial class StorageSessionTransferTests
{
    [Fact]
    public void PreparationCannotReenterThroughDecoder()
    {
        var source = StorageGameSession.Restore(Seed(), Parent(1));
        var destination = source.Transfer(prepare =>
        {
            var scope = Parent(10, _ => Assert.Throws<InvalidOperationException>(() => prepare(Parent(2))));
            prepare(scope);
        });
        Assert.True(destination.TryExecuteNext());
        Assert.Equal(25, Value(destination));
    }

    [Fact]
    public void PreparationRejectsMissingCommandBeforeEnqueue()
    {
        var source = StorageGameSession.Restore(Seed(), Parent(1));
        var descriptor = new StorageCommandDescriptor("missing", JsonSerializer.SerializeToElement(1));
        new InSeparateScopeCommand(new ActionCommand(() =>
            IoC.Resolve<ICommand>("IoC.Register", "Storage.Commands.missing", _ => new MissingCommandCodec()).Execute()),
            source.Scope).Execute();
        Assert.Throws<InvalidDataException>(() => source.Enqueue(descriptor));
        Assert.Equal(1, source.PendingCount);
        Assert.True(source.TryExecuteNext());
        Assert.False(source.TryExecuteNext());
    }

    private sealed class MissingCommandCodec : IStorageCommandCodec
    {
        public ICommand Decode(JsonElement payload, IGameEntityReader entities) => null!;
    }
}
