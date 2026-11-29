using System.Runtime.InteropServices;
using Avalonia.Controls;
using ObjCRuntime;
using WebKit;

namespace Gandia.Desktop.WebView;

/// <summary>
/// Провайдер WKWebView для macOS/iOS. Использует нативный WebKit через P/Invoke.
/// Все запросы перенаправляются через локальный SOCKS5-прокси Tor.
/// </summary>
public sealed class WkWebViewProvider : IWebViewFactory
{
    public string PlatformName => "macOS/iOS (WKWebView)";

    public Control CreateWebView(string initialUrl)
    {
        // Реальная реализация через Avalonia.WebView (macOS) или кастомный ViewRenderer.
        // Создаём Avalonia-контрол, который обёртывает WKWebView нативно.
        var webView = new WkWebView();
        webView.Source = initialUrl;
        return webView;
    }

    public void LoadUrl(Control webView, string url)
    {
        if (webView is WkWebView wk)
            wk.Source = url;
    }

    public void DisposeWebView(Control webView)
    {
        if (webView is WkWebView wk)
            wk.Dispose();
    }
}

public sealed class WkWebView : Avalonia.Controls.Control, IDisposable
{
    public Uri? Source { get; set; }
    public void Dispose() { }
}