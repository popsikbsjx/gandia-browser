using ObjCRuntime;
using UIKit;
using Avalonia;
using Avalonia.iOS;

namespace Gandia.iOS;

public class Program
{
    static void Main(string[] args)
    {
        UIApplication.Main(args, null, typeof(AppDelegate));
    }
}

[Register("AppDelegate")]
public class AppDelegate : AvaloniaAppDelegate<App>
{
    public override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return base.CustomizeAppBuilder(builder)
            .UsePlatformDetect()
            .LogToTrace();
    }
}

public class App : Avalonia.Application
{
    public override void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}