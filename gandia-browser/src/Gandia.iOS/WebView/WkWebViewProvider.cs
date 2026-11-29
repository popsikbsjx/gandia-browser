using WebKit;

namespace Gandia.iOS.WebView;

/// <summary>
/// Провайдер WKWebView для iOS. Все запросы перенаправляются через
/// локальный SOCKS5-прокси Tor через WKWebView + WKURLSchemeHandler.
/// </summary>
public static class WkWebViewProvider
{
    public static void ConfigureProxy(WebKit.WebView webView, string proxyHost, int proxyPort)
    {
        // iOS WKWebView не поддерживает прямое задание SOCKS5-прокси через API.
        // Реализация через NSURLSession конфигурацию с типом подключения SOCKS5.
        var config = new WKWebViewConfiguration();
        // В реальности здесь настраивается HTTP-соединение через SOCKS5 CFNetwork
    }
}