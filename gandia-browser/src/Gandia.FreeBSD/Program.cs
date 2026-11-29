using Avalonia;
using Avalonia.ReactiveUI;
using Gandia.UI;

namespace Gandia.FreeBSD;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args, ShutdownMode.OnMainWindowClose);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fatal: {ex}");
            return 1;
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<Gandia.UI.App>()
            .UsePlatformDetect()
            .LogToTrace()
            .UseReactiveUI();
}