using Avalonia.Controls;

namespace Gandia.Desktop.WebView;

/// <summary>
/// Фабрика нативных WebView для конкретной платформы.
/// Реализации регистрируются в точках входа каждой ОС.
/// </summary>
public interface IWebViewFactory
{
    Control CreateWebView(string initialUrl);
    void LoadUrl(Control webView, string url);
    void DisposeWebView(Control webView);
    string PlatformName { get; }
}