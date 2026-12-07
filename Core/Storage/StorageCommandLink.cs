namespace SpaceBattle.Lib;

public sealed class StorageCommandLink : ICommand
{
    internal StorageCommandLink(Guid id) => Id = id;
    public Guid Id { get; }
    internal ICommand? Target { private get; set; }

    public void Execute() => (Target ?? throw new InvalidOperationException("Command has not been restored.")).Execute();
}

public sealed class StorageCommandLinkCodec : IStorageValueCodec
{
    public System.Text.Json.JsonElement Encode(object value, IReadOnlyDictionary<string, IGameItem> entities) =>
        System.Text.Json.JsonSerializer.SerializeToElement(((StorageCommandLink)value).Id);

    public object Decode(System.Text.Json.JsonElement payload, IGameEntityReader entities) =>
        IoC.Resolve<StorageCommandLink>("Storage.CommandLink", payload.GetGuid());
}