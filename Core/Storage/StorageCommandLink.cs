namespace SpaceBattle.Lib;

public sealed class StorageCommandLink : ICommand
{
    private readonly Action<ICommand> _execute;

    internal StorageCommandLink(Guid id, Action<ICommand> execute)
    {
        Id = id;
        _execute = execute;
    }
    public Guid Id { get; }
    internal ICommand? Target { private get; set; }

    public void Execute() => _execute(Target ?? throw new InvalidOperationException("Command has not been restored."));
}

public sealed class StorageDetachedCommandReference;

public sealed class StorageCommandLinkCodec : IStorageValueCodec
{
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