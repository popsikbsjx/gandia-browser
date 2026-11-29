namespace Gandia.Core.Models;

/// <summary>
/// Снимок телеметрии конвейера «Сито» для отображения в UI.
/// Все свойства вызываются из UI-потока через MVVM.
/// </summary>
public sealed class TelemetrySnapshot
{
    public bool TorConnected { get; set; }
    public string TorStatus { get; set; } = "Disconnected";
    public string CurrentNode { get; set; } = "—";
    public int TrackersBlocked { get; set; }
    public int RequestsSieved { get; set; }
    public double PurityPercent { get; set; }
    public long BytesIn { get; set; }
    public long BytesOut { get; set; }
    public ulong SessionUptimeSeconds { get; set; }
    public DateTimeOffset LastUpdated { get; set; } = DateTimeOffset.UtcNow;
}