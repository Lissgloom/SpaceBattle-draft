using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpaceBattle.Lib;

public sealed record StorageCommandDescriptor(string Codec, JsonElement Payload)
{
    [JsonRequired]
    public Guid Id { get; init; } = Guid.NewGuid();
}
public sealed record StorageEncodedProperty(string Name, string Codec, JsonElement Payload);
public sealed record StorageEntitySnapshot(string Id, StorageEncodedProperty[] Properties);
public sealed record StorageSnapshot(string Profile, [property: JsonRequired] long Generation, StorageEntitySnapshot[] Entities, StorageCommandDescriptor[] Pending)
{
    public const int CurrentSchemaVersion = 1;
    [JsonRequired]
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    internal static JsonElement CopyPayload(JsonElement payload)
    {
        try { return JsonElement.Parse(payload.GetRawText(), new JsonDocumentOptions { AllowDuplicateProperties = false }); }
        catch (JsonException error) { throw new FormatException("Invalid storage payload JSON.", error); }
    }

    internal static StorageSnapshot Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        StorageSnapshot model;
        try
        {
            model = JsonSerializer.Deserialize<StorageSnapshot>(bytes, new JsonSerializerOptions { AllowDuplicateProperties = false, PropertyNameCaseInsensitive = true })
                ?? throw new FormatException("Missing storage snapshot.");
        }
        catch (JsonException error) { throw new FormatException("Invalid storage snapshot JSON.", error); }
        StorageGuard.RejectFormat(model.SchemaVersion != CurrentSchemaVersion,
            "Unsupported storage snapshot version.");
        StorageGuard.RejectFormat(string.IsNullOrWhiteSpace(model.Profile) || model.Generation < 0 || model.Entities is null || model.Pending is null,
            "Invalid snapshot header.");
        var commandIds = new HashSet<Guid>();
        foreach (var command in model.Pending)
        {
            StorageGuard.RejectFormat(command is null || command.Id == Guid.Empty || !commandIds.Add(command.Id) ||
                string.IsNullOrWhiteSpace(command.Codec) || command.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null,
                "Invalid or duplicate FIFO entry.");
        }
        var entityIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entity in model.Entities)
        {
            StorageGuard.RejectFormat(entity is null || string.IsNullOrWhiteSpace(entity.Id) || !entityIds.Add(entity.Id) || entity.Properties is null,
                "Invalid or duplicate entity.");
            var propertyNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in entity.Properties)
            {
                StorageGuard.RejectFormat(property is null || string.IsNullOrWhiteSpace(property.Name) || !propertyNames.Add(property.Name) ||
                    string.IsNullOrWhiteSpace(property.Codec) || property.Payload.ValueKind == JsonValueKind.Undefined,
                    "Invalid or duplicate property.");
            }
        }
        return model;
    }
}

public interface IStorageProfile
{
    IReadOnlyDictionary<string, string> GetProperties(string entityId);
    void Configure();
    void RestoreRuntimeProperties(string entityId, IGameItem item) { }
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
