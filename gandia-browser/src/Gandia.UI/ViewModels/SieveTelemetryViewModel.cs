using System.Reactive.Linq;
using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using Gandia.Core.Models;

namespace Gandia.UI.ViewModels;

/// <summary>
/// Виджет телеметрии конвейера «Сито»: статус Tor, текущий NoAuth-узел,
/// количество отсеянных трекеров, чистота потока в процентах.
/// </summary>
public partial class SieveTelemetryViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _torConnected;

    [ObservableProperty]
    private string _torStatus = "Disconnected";

    [ObservableProperty]
    private string _currentNode = "—";

    [ObservableProperty]
    private int _trackersBlocked;

    [ObservableProperty]
    private int _requestsSieved;

    [ObservableProperty]
    private double _purityPercent;

    [ObservableProperty]
    private long _bytesIn;

    [ObservableProperty]
    private long _bytesOut;

    [ObservableProperty]
    private string _uptime = "00:00:00";

    public void Update(TelemetrySnapshot snapshot)
    {
        TorConnected = snapshot.TorConnected;
        TorStatus = snapshot.TorStatus;
        CurrentNode = snapshot.CurrentNode;
        TrackersBlocked = snapshot.TrackersBlocked;
        RequestsSieved = snapshot.RequestsSieved;
        PurityPercent = snapshot.PurityPercent;
        BytesIn = snapshot.BytesIn;
        BytesOut = snapshot.BytesOut;

        var ts = TimeSpan.FromSeconds(snapshot.SessionUptimeSeconds);
        Uptime = ts.ToString(@"hh\:mm\:ss");
    }
}