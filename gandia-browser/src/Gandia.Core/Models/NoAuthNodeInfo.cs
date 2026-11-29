namespace Gandia.Core.Models;

/// <summary>
/// Информация о кандидате NoAuth-узла.
/// </summary>
public sealed class NoAuthNodeInfo
{
    public required string OnionAddress { get; init; }
    public required int Port { get; init; }
    public required string PublicKeyBase64 { get; init; }
    public string[] Capabilities { get; init; } = Array.Empty<string>();
    public long LatencyMs { get; set; }
    public DateTimeOffset LastSeen { get; set; } = DateTimeOffset.UtcNow;
    public int FailureCount { get; set; }
    public bool IsHealthy => FailureCount < 3 && LatencyMs > 0;

    public string DisplayId => $"{OnionAddress}:{Port}";
}