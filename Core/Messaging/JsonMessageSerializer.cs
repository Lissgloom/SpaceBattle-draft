namespace SpaceBattle.Lib;

public sealed class JsonMessageSerializer : IMessageSerializer
{
    public byte[] Serialize<T>(T message) { ArgumentNullException.ThrowIfNull(message); return System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(message); }
    public T Deserialize<T>(byte[] payload) { ArgumentNullException.ThrowIfNull(payload); return System.Text.Json.JsonSerializer.Deserialize<T>(payload) ?? throw new System.Text.Json.JsonException("Null message."); }
}
