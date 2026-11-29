using System.Text.Json.Serialization;

namespace Gandia.Core.Models;

/// <summary>
/// Универсальный пакет протокола «ИИ-Сито».
/// Клиент Gandia <-> NoAuth-узел.
/// Сериализуется через System.Text.Json Source Generators (Native AOT safe).
/// </summary>
[JsonSerializable(typeof(SievePacket))]
[JsonSerializable(typeof(SieveRequest))]
[JsonSerializable(typeof(SieveResponse))]
[JsonSerializable(typeof(AiQuery))]
[JsonSerializable(typeof(AiResponse))]
[JsonSerializable(typeof(NodeAnnouncement))]
public sealed partial class SievePacketContext : JsonSerializerContext
{
}

public sealed class SievePacket
{
    [JsonPropertyName("ver")]
    public required uint Version { get; init; } = 1;

    [JsonPropertyName("type")]
    public required PacketType Type { get; init; }

    [JsonPropertyName("sid")]
    public required string SessionId { get; init; } = string.Empty;

    [JsonPropertyName("nonce")]
    public required string Nonce { get; init; } = string.Empty;

    [JsonPropertyName("pow")]
    public required string ProofOfWork { get; init; } = string.Empty;

    [JsonPropertyName("ts")]
    public required long TimestampUtcTicks { get; init; } = DateTimeOffset.UtcNow.Ticks;

    [JsonPropertyName("payload")]
    public required byte[] Payload { get; init; } = Array.Empty<byte>();
}

public enum PacketType : uint
{
    HttpRequest = 1,
    HttpResponse = 2,
    AiQuery = 3,
    AiResponse = 4,
    NodeAnnouncement = 5,
    KeepAlive = 6,
    Error = 7
}

public sealed class SieveRequest
{
    [JsonPropertyName("method")]
    public required string Method { get; init; }

    [JsonPropertyName("scheme")]
    public required string Scheme { get; init; } = "https";

    [JsonPropertyName("host")]
    public required string Host { get; init; }

    [JsonPropertyName("path")]
    public required string Path { get; init; } = "/";

    [JsonPropertyName("query")]
    public required string Query { get; init; } = string.Empty;

    [JsonPropertyName("headers")]
    public required Dictionary<string, string> Headers { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("body")]
    public required string BodyBase64Url { get; init; } = string.Empty;
}

public sealed class SieveResponse
{
    [JsonPropertyName("status")]
    public required int StatusCode { get; init; }

    [JsonPropertyName("reason")]
    public required string ReasonPhrase { get; init; } = string.Empty;

    [JsonPropertyName("headers")]
    public required Dictionary<string, string> Headers { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("body")]
    public required string BodyBase64Url { get; init; } = string.Empty;

    [JsonPropertyName("trackers_blocked")]
    public required int TrackersBlocked { get; init; }

    [JsonPropertyName("purity_percent")]
    public required double PurityPercent { get; init; }
}

public sealed class AiQuery
{
    [JsonPropertyName("prompt")]
    public required string Prompt { get; init; }

    [JsonPropertyName("context_url")]
    public required string ContextUrl { get; init; } = string.Empty;

    [JsonPropertyName("mode")]
    public required string Mode { get; init; } = "summary"; // summary | translate | phishing-check
}

public sealed class AiResponse
{
    [JsonPropertyName("text")]
    public required string Text { get; init; } = string.Empty;

    [JsonPropertyName("done")]
    public required bool Done { get; init; }
}

public sealed class NodeAnnouncement
{
    [JsonPropertyName("onion")]
    public required string OnionAddress { get; init; }

    [JsonPropertyName("port")]
    public required int Port { get; init; }

    [JsonPropertyName("pubkey")]
    public required string PublicKeyBase64 { get; init; }

    [JsonPropertyName("capabilities")]
    public required string[] Capabilities { get; init; } = Array.Empty<string>();

    [JsonPropertyName("ttl")]
    public required int TtlSeconds { get; init; }
}