namespace SpaceBattle.Lib;

internal interface IStorageQueueReference
{
    void RequireMembership(IReadOnlyDictionary<Guid, StorageCommandLink> pending);
}

internal interface IStorageLinkCodec
{
    void Detach(IGameItem item, string propertyName);
}

public sealed class StorageCommandLink : ICommand, IStorageQueueReference
{
    private readonly Action<Guid, ICommand> _execute;

    internal StorageCommandLink(Guid id, Action<Guid, ICommand> execute)
    {
        Id = id;
        _execute = execute;
    }
    public Guid Id { get; }
    internal ICommand? Target { private get; set; }

    void IStorageQueueReference.RequireMembership(IReadOnlyDictionary<Guid, StorageCommandLink> pending) =>
        StorageGuard.RejectState(!ReferenceEquals(pending.GetValueOrDefault(Id), this),
            $"Command link {Id} does not refer to an entry in the saved FIFO.");

    public void Execute() => _execute(Id, Target ?? throw new InvalidOperationException("Command has not been restored."));
}

public sealed class StorageDetachedCommandReference;

public sealed class StorageCommandLinkCodec : IStorageValueCodec, IStorageLinkCodec
{
    void IStorageLinkCodec.Detach(IGameItem item, string propertyName) =>
        item.SetProperty(propertyName, new StorageDetachedCommandReference());

    public System.Text.Json.JsonElement Encode(object value, IReadOnlyDictionary<string, IGameItem> entities)
    {
        ArgumentNullException.ThrowIfNull(value);
        Guid? id = value is StorageDetachedCommandReference ? null : ((StorageCommandLink)value).Id;
        return System.Text.Json.JsonSerializer.SerializeToElement(id);
    }

    public object Decode(System.Text.Json.JsonElement payload, IGameEntityReader entities) =>
        payload.ValueKind == System.Text.Json.JsonValueKind.Null ? new StorageDetachedCommandReference()
            : IoC.Resolve<StorageCommandLink>("Storage.CommandLink", payload.GetGuid());
}
