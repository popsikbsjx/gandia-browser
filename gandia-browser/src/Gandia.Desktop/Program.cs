using Avalonia;
using Avalonia.Controls.Application;
using Avalonia.ReactiveUI;
using Gandia.Tor;
using Gandia.AI.Sieve;
using Gandia.UI.Views;
using Gandia.Core.Memory;

namespace Gandia.Desktop;

internal static class Program
{
    // Инициализация One Time с ArrayPool для предварительного разогрева пула буферов
    static Program()
    {
        // Разогреваем общий пул буферов сетевых пакетов
        var warmup = ArrayPool<byte>.Shared.Rent(4096);
        ArrayPool<byte>.Shared.Return(warmup);
    }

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