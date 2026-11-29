namespace Gandia.Core.Models;

/// <summary>
/// Состояние вкладки для механизма хibernation (заморозки).
/// Позволяет агрессивно выгружать неактивные вкладки, сохраняя
/// DOM-состояние или скриншот в сжатом буфере.
/// </summary>
public sealed class TabState
{
    public required string TabId { get; init; }
    public required string Url { get; init; }
    public required string Title { get; set; } = string.Empty;
    public required byte[] ScreenshotJpeg { get; set; } = Array.Empty<byte>();
    public DateTimeOffset LastAccessed { get; set; } = DateTimeOffset.UtcNow;
    public TimeSpan IdleTime => DateTimeOffset.UtcNow - LastAccessed;
    public bool IsFrozen { get; set; }
    public long MemoryEstimatedBytes { get; set; }

    public void Touch() => LastAccessed = DateTimeOffset.UtcNow;
}