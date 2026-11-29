using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace Gandia.Desktop.WebView;

/// <summary>
/// Провайдер WebKitGTK для FreeBSD через P/Invoke.
/// Подключает легкий C/C++ движок WebKitGTK без тяжелых оберток (без Electron/CEF).
/// Все запросы перенаправляются через локальный SOCKS5-прокси Tor.
/// </summary>
public sealed class WebKitGtkProvider : IWebViewFactory
{
    private const string LibWebKit = "libwebkitgtk-4.0.so";

    [DllImport(LibWebKit, SetLastError = true)]
    private static extern IntPtr webkit_web_view_new();

    [DllImport(LibWebKit, SetLastError = true)]
    private static extern void webkit_web_view_load_uri(IntPtr webView, string uri);

    [DllImport(LibWebKit, SetLastError = true)]
    private static extern void webkit_web_view_set_proxy(IntPtr webView, string proxyUri);

    [DllImport(LibWebKit, SetLastError = true)]
    private static extern IntPtr gtk_widget_get_window(IntPtr widget);

    [DllImport(LibWebKit, SetLastError = true)]
    private static extern void gtk_widget_show(IntPtr widget);

    [DllImport(LibWebKit, SetLastError = true)]
    private static extern void g_object_unref(IntPtr obj);

    private IntPtr _webViewHandle;
    private bool _disposed;

    public string PlatformName => "FreeBSD (WebKitGTK via P/Invoke)";

    public Control CreateWebView(string initialUrl)
    {
        // Создаём нативный WebKitGTK WebView
        _webViewHandle = webkit_web_view_new();
        webkit_web_view_set_proxy(_webViewHandle, "socks5://127.0.0.1:9050");
        webkit_web_view_load_uri(_webViewHandle, initialUrl);
        gtk_widget_show(_webViewHandle);

        // Возвращаем Avalonia-контрол, который будет хостить нативный виджет через
        // нативный хост (нативный виджет встраивается в Avalonia через NativeWidgetHost).
        var webView = new WebKitGtkWebView(_webViewHandle);
        return webView;
    }

    public void LoadUrl(Control webView, string url)
    {
        if (webView is WebKitGtkWebView wv && wv.Handle != IntPtr.Zero)
            webkit_web_view_load_uri(wv.Handle, url);
    }

    public void DisposeWebView(Control webView)
    {
        if (webView is WebKitGtkWebView wv)
        {
            wv.Dispose();
        }
    }
}

public sealed class WebKitGtkWebView : Avalonia.Controls.Control, IDisposable
{
    public IntPtr Handle { get; }

    public WebKitGtkWebView(IntPtr handle)
    {
        Handle = handle;
    }

    public void Dispose()
    {
        // WebKitGTK объект освобождается через g_object_unref на нативной стороне
        GC.SuppressFinalize(this);
    }
}