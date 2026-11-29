using Avalonia.Controls;

namespace Gandia.Desktop.WebView;

/// <summary>
/// Выбор нативного WebView в зависимости от ОС.
/// Нативно использует системный WebView (без Electron/CEF):
///  - Windows  → WebView2 (Edge)
///  - macOS/iOS → WKWebView
///  - FreeBSD/Linux → WebKitGTK через P/Invoke
/// </summary>
public static class DesktopWebViewProvider
{
    public static IWebViewFactory Current { get; } = CreatePlatformFactory();

    private static IWebViewFactory CreatePlatformFactory()
    {
        if (OperatingSystem.IsWindows())
            return new WebView2Provider();
        if (OperatingSystem.IsMacOS())
            return new WkWebViewProvider();
        if (OperatingSystem.IsFreeBSD() || OperatingSystem.IsLinux())
            return new WebKitGtkProvider();

        throw new PlatformNotSupportedException($"Platform {Environment.OSVersion.Platform} is not supported");
    }
}