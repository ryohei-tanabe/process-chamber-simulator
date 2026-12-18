using System.Text.Json;

namespace Equipment.Shared;

/// <summary>改行区切りJSONの変換ヘルパー（HelloTcp と同じ考え方）。</summary>
public static class LineJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string Serialize(ProtocolMessage message) =>
        JsonSerializer.Serialize(message, Options);

    public static ProtocolMessage? Deserialize(string line) =>
        JsonSerializer.Deserialize<ProtocolMessage>(line, Options);
}
