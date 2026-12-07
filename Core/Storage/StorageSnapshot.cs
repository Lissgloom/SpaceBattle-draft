using System.Text.Json;

namespace SpaceBattle.Lib;

public sealed record StorageCommandDescriptor(string Codec, JsonElement Payload);
public sealed record StorageEncodedProperty(string Name, string Codec, JsonElement Payload);
public sealed record StorageEntitySnapshot(string Id, StorageEncodedProperty[] Properties);
public sealed record StorageSnapshot(string Profile, long Generation, StorageEntitySnapshot[] Entities, StorageCommandDescriptor[] Pending);

public interface IStorageProfile
{
    IReadOnlyDictionary<string, string> GetProperties(string entityId);
    void Configure();
}

public interface IStorageValueCodec
{
    JsonElement Encode(object value, IReadOnlyDictionary<string, IGameItem> entities);
    object Decode(JsonElement payload, IGameEntityReader entities);
}

public interface IStorageCommandCodec
{
    ICommand Decode(JsonElement payload, IGameEntityReader entities);
}