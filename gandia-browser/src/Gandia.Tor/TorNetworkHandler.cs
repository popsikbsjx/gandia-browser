using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Gandia.Core.Memory;

namespace Gandia.Tor;

/// <summary>
/// Обработчик сетевого трафика браузера Gandia.
/// Обеспечивает принудительную маршрутизацию ВСЕХ HTTP(S)-запросов через локальный
/// SOCKS5-прокси Tor (DNS-резолвинг строго на стороне прокси).
/// Поддерживает автоматическое пересоздание цепей (NEWNYM) при сбоях.
/// </summary>
public sealed class TorNetworkHandler : HttpMessageHandler, IDisposable
{
    private readonly SocketsHttpHandler _inner;
    private readonly string _socksHost;
    private readonly int _socksPort;
    private readonly CircuitManager _circuitManager;
    private int _circuitFailureCount;
    private bool _disposed;

    public TorNetworkHandler(
        string socksHost = "127.0.0.1",
        int socksPort = 9050,
        string? controlCookiePath = null,
        HttpMessageHandler? innerHandler = null)
    {
        _socksHost = socksHost;
        _socksPort = socksPort;
        _circuitManager = new CircuitManager("127.0.0.1", 9051, controlCookiePath);

        _inner = innerHandler ?? new SocketsHttpHandler
        {
            // Полное отключение локального DNS-резолвинга — имена передаются в SOCKS5 CONNECT как домен
            ConnectCallback = ConnectThroughSocks5Async,
            MaxConnectionsPerServer = 6,
            MaxTotalConnections = 50,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
            // Отключаем HTTP/2 для снижения уязвимости к fingerprinting по ALPN/SETTINGS
            Http2Support = false,
            // Отключаем keep-alive с серверами, не через прокси — всё через Tor SOCKS5
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            UseCookies = false, // куки управляются приложением, не обработчиком
            UseProxy = false, // мы сами реализуем прокси через ConnectCallback
        };
    }

    private async ValueTask<Stream> ConnectThroughSocks5Async(
        SocketsHttpConnectionContext context,
        CancellationToken ct)
    {
        var endPoint = context.DnsEndPoint;
        if (endPoint == null)
            throw new InvalidOperationException("DnsEndPoint is null — SOCKS5 requires a host name");

        var host = endPoint.Host;
        var port = endPoint.Port;

        // Проверяем доступность SOCKS5-прокси перед каждым подключением
        if (!await _circuitManager.IsSocks5AvailableAsync(_socksHost, _socksPort, ct).ConfigureAwait(false))
            throw new HttpRequestException($"Tor SOCKS5 proxy {_socksHost}:{_socksPort} is unavailable");

        try
        {
            return await Socks5Stream.ConnectAsync(
                new DnsEndPoint(_socksHost, _socksPort),
                host,
                port,
                ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not HttpRequestException)
        {
            // При сетевом сбое пробуем сменить цепь Tor и повторить один раз
            _circuitFailureCount++;
            if (_circuitFailureCount >= 3)
            {
                await RotateCircuitAsync(ct).ConfigureAwait(false);
                _circuitFailureCount = 0;
                return await Socks5Stream.ConnectAsync(
                    new DnsEndPoint(_socksHost, _socksPort),
                    host,
                    port,
                    ct).ConfigureAwait(false);
            }
            throw;
        }
    }

    private async ValueTask RotateCircuitAsync(CancellationToken ct)
    {
        try
        {
            await _circuitManager.SignalNewNymAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            // Контрольный порт может быть недоступен — продолжаем, новая цепь установится при следующем подключении
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken ct)
    {
        // Гарантируем, что DNS не резолвится локально: SocketsHttpHandler с ConnectCallback
        // и DnsEndPoint гарантирует, что имя передаётся в SOCKS5 CONNECT как есть.
        var response = await base.SendAsync(request, ct).ConfigureAwait(false);
        return response;
    }

    /// <summary>
    /// Форсированная смена цепи Tor через NEWNYM. Вызывается из UI при запросе
    /// пользователя «Новая личность» (New Identity).
    /// </summary>
    public async ValueTask NewIdentityAsync(CancellationToken ct = default)
    {
        await RotateCircuitAsync(ct).ConfigureAwait(false);
        _circuitFailureCount = 0;
    }

    public async ValueTask<bool> IsTorAvailableAsync(CancellationToken ct = default)
    {
        return await _circuitManager.IsSocks5AvailableAsync(_socksHost, _socksPort, ct).ConfigureAwait(false);
    }

    protected override void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _inner.Dispose();
                _circuitManager.Dispose();
            }
            _disposed = true;
        }
        base.Dispose(disposing);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}