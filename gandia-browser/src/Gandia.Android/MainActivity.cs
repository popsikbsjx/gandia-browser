using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Webkit;
using Avalonia;
using Avalonia.Android;

namespace Gandia.Android;

[Activity(
    Label = "Gandia Browser",
    Theme = "@style/MyTheme.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity<App>
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Android System WebView — все запросы через SOCKS5-прокси Tor (настройка через Proxy-селектор)
        WebView.SetWebContentsDebuggingEnabled(false);
    }

    protected override void OnResume()
    {
        base.OnResume();
    }

    protected override void OnPause()
    {
        base.OnPause();
    }
}

public class App : Application
{
    public override void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}