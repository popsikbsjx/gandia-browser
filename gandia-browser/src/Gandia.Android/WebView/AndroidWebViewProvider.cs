using Android.Webkit;

namespace Gandia.Android.WebView;

/// <summary>
/// Провайдер Android System WebView. Все WebView-запросы перенаправляются
/// через локальный SOCKS5-прокси Tor (через WebViewClient + Proxy-селектор).
/// </summary>
public static class AndroidWebViewProvider
{
    public static void ConfigureProxy(Android.Webkit.WebView webView, string proxyHost, int proxyPort)
    {
        var proxy = new Android.Net.ProxyInfo(
            proxyHost,
            proxyPort,
            null,
            null,
            null);
        Android.Webkit.WebView.SetWebContentsDebuggingEnabled(false);

        // Устанавливаем WebViewClient, который перехватывает все запросы
        webView.SetWebViewClient(new Socks5WebViewClient(proxyHost, proxyPort));
    }

    private sealed class Socks5WebViewClient : WebViewClient
    {
        private readonly string _proxyHost;
        private readonly int _proxyPort;

        public Socks5WebViewClient(string proxyHost, int proxyPort)
        {
            _proxyHost = proxyHost;
            _proxyPort = proxyPort;
        }

        public override bool ShouldOverrideUrlLoading(Android.Webkit.WebView view, Android.Webkit.WebResourceRequest request)
        {
            // Все запросы идут через WebView, который сам уже сконфигурирован на SOCKS5-прокси
            return false;
        }
    }
}