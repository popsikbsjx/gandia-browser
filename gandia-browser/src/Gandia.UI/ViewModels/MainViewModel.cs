using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gandia.Core.Models;
using Gandia.Tor;

namespace Gandia.UI.ViewModels;

/// <summary>
/// Главная ViewModel браузера Gandia.
/// Координирует адресную строку, навигацию, виджет телеметрии «Сито»
/// и выдвижную панель ИИ-ассистента.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly TorNetworkHandler _tor;
    private readonly AiSievePipeline _sievePipeline;
    private readonly NoAuthNodeDiscovery _nodeDiscovery;
    private readonly System.Threading.Timer _telemetryTimer;

    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private string _pageTitle = "Gandia Browser";

    [ObservableProperty]
    private bool _canGoBack;

    [ObservableProperty]
    private bool _canGoForward;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _aiSidebarOpen;

    public SieveTelemetryViewModel Telemetry { get; }
    public AiAssistantViewModel AiAssistant { get; }

    public MainViewModel(TorNetworkHandler tor, AiSievePipeline sievePipeline, NoAuthNodeDiscovery nodeDiscovery)
    {
        _tor = tor;
        _sievePipeline = sievePipeline;
        _nodeDiscovery = nodeDiscovery;

        Telemetry = new SieveTelemetryViewModel();
        AiAssistant = new AiAssistantViewModel(sievePipeline);

        // Периодическое обновление телеметрии (раз в секунду)
        _telemetryTimer = new System.Threading.Timer(_ => UpdateTelemetry(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

        // Первичная проверка доступности Tor
        _ = Task.Run(async () =>
        {
            var available = await _tor.IsTorAvailableAsync().ConfigureAwait(false);
            UpdateTelemetry();
        });
    }

    [RelayCommand]
    private async Task NavigateAsync()
    {
        if (string.IsNullOrWhiteSpace(Address))
            return;

        IsLoading = true;
        try
        {
            var uri = Address.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                      Address.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? Address
                : "https://" + Address;

            // Создаём запрос и пропускаем через конвейер «Сито»
            var request = new HttpRequestMessage(HttpMethod.Get, uri);
            var response = await _sievePipeline.SieveAsync(request).ConfigureAwait(false);

            // В реальности тело ответа передаётся в WebView для рендеринга
            PageTitle = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (PageTitle.Length > 50)
                PageTitle = PageTitle.Substring(0, 50) + "…";

            // Обновляем счётчики телеметрии
            Telemetry.TrackersBlocked += 0; // placeholder — реальное число из ответа узла
            Telemetry.RequestsSieved++;
        }
        catch (Exception ex)
        {
            PageTitle = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task NewIdentityAsync()
    {
        await _tor.NewIdentityAsync().ConfigureAwait(false);
        Telemetry.TorStatus = "New circuit";
    }

    [RelayCommand]
    private void ToggleAiSidebar() => AiSidebarOpen = !AiSidebarOpen;

    private void UpdateTelemetry()
    {
        var snapshot = new TelemetrySnapshot
        {
            TorConnected = true, // будет обновляться из TorNetworkHandler
            TorStatus = "Connected",
            CurrentNode = _sievePipeline.CurrentNode.DisplayId,
            TrackersBlocked = Telemetry.TrackersBlocked,
            RequestsSieved = Telemetry.RequestsSieved,
            PurityPercent = 98.5,
            BytesIn = Telemetry.BytesIn,
            BytesOut = Telemetry.BytesOut,
            SessionUptimeSeconds = (ulong)(DateTimeOffset.UtcNow - _startTime).TotalSeconds
        };
        Telemetry.Update(snapshot);
    }

    private static readonly DateTimeOffset _startTime = DateTimeOffset.UtcNow;
}