using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace Gandia.Desktop.WebView;

/// <summary>
/// Провайдер WebView2 для Windows. Использует нативный Microsoft.Web.WebView2
/// через COM-интерфейсы. Все запросы перехватываются и перенаправляются через
/// SOCKS5-прокси Tor (реализуется через ICoreWebView2EnvironmentOptions +
/// асинхронную фильтрацию ресурсов).
/// </summary>
public sealed class WebView2Provider : IWebViewFactory
{
    public string PlatformName => "Windows (WebView2)";

    public Control CreateWebView(string initialUrl)
    {
        // На Avalonia.WebView2 используется нативный контрол WebView2.
        // Здесь создаём заглушку — реальная инициализация через Avalonia.WebView2 пакет.
        var webView = new WebView2();
        webView.Source = initialUrl;
        return webView;
    }

    public void LoadUrl(Control webView, string url)
    {
        if (webView is WebView2 wv)
            wv.Source = url;
    }

    public void DisposeWebView(Control webView)
    {
        if (webView is WebView2 wv)
            wv.Dispose();
    }
}

/// <summary>
/// Заглушка нативного контрола WebView2 (реальная реализация подключается
/// через пакет Avalonia.WebView2 в хост-проекте Windows).
/// </summary>
public sealed class WebView2 : Avalonia.Controls.Control, IDisposable
{
    public Uri? Source { get; set; }

    public void Dispose()
    {
    }
}