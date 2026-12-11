using System.Text.Json;

namespace SpaceBattle.Lib;

public sealed class JsonMessageSerializer : IMessageSerializer
{
    private readonly JsonSerializerOptions _options = new() { RespectRequiredConstructorParameters = true };

    public byte[] Serialize<T>(T message) { ArgumentNullException.ThrowIfNull(message); return JsonSerializer.SerializeToUtf8Bytes(message); }

    public T Deserialize<T>(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        using var document = Parse(payload);
        return document.RootElement.Deserialize<T>(_options) ?? throw new JsonException("Null message.");
    }

    private static JsonDocument Parse(byte[] payload)
    {
        try { return JsonDocument.Parse(payload, new JsonDocumentOptions { AllowDuplicateProperties = false }); }
        catch (JsonException error) { throw new JsonException("Invalid JSON payload.", error); }
    }
}
