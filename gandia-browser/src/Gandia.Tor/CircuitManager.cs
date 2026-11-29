using System.Net.Sockets;

namespace Gandia.Tor;

/// <summary>
/// Менеджер цепей Tor (циркуитов). Обеспечивает принудительную смену цепи
/// через сигнал NEWNYM на контрольный порт Tor (по умолчанию 9051),
/// а также отслеживает состояние локального SOCKS5-прокси.
/// </summary>
public sealed class CircuitManager : IDisposable
{
    private readonly string _controlHost;
    private readonly int _controlPort;
    private readonly string _authCookiePath;
    private bool _disposed;

    public CircuitManager(string controlHost = "127.0.0.1", int controlPort = 9051, string? authCookiePath = null)
    {
        _controlHost = controlHost;
        _controlPort = controlPort;
        _authCookiePath = authCookiePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".tor", "control_auth_cookie");
    }

    /// <summary>
    /// Отправляет сигнал NEWNYM控制 порту Tor, forcing создание новой цепи.
    /// Требует аутентификации по cookie (Hash-based), которая генерируется Tor-демона.
    /// </summary>
    public async ValueTask SignalNewNymAsync(CancellationToken ct = default)
    {
        using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(_controlHost, _controlPort, ct).ConfigureAwait(false);
        using var stream = new NetworkStream(socket, ownsSocket: true);

        var cookie = File.Exists(_authCookiePath) ? await File.ReadAllBytesAsync(_authCookiePath, ct).ConfigureAwait(false) : Array.Empty<byte>();
        var authCmd = cookie.Length > 0
            ? $"AUTHENTICATE {Convert.ToBase64String(cookie)}\r\n"
            : "AUTHENTICATE\r\n";

        await WriteLineAsync(stream, authCmd, ct).ConfigureAwait(false);
        var authResp = await ReadLineAsync(stream, ct).ConfigureAwait(false);
        if (!authResp.StartsWith("250 "))
            throw new TorException($"Tor control auth failed: {authResp}");

        await WriteLineAsync(stream, "SIGNAL NEWNYM\r\n", ct).ConfigureAwait(false);
        var signalResp = await ReadLineAsync(stream, ct).ConfigureAwait(false);
        if (!signalResp.StartsWith("250 "))
            throw new TorException($"SIGNAL NEWNYM failed: {signalResp}");
    }

    /// <summary>
    /// Проверяет, жив ли локальный Tor SOCKS5-прокси (попытка подключения).
    /// </summary>
    public async ValueTask<bool> IsSocks5AvailableAsync(string socksHost, int socksPort, CancellationToken ct = default)
    {
        try
        {
            using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            await socket.ConnectAsync(socksHost, socksPort, cts.Token).ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task WriteLineAsync(Stream stream, string text, CancellationToken ct)
    {
        var data = System.Text.Encoding.UTF8.GetBytes(text);
        await stream.WriteAsync(data, ct).ConfigureAwait(false);
    }

    private static async Task<string> ReadLineAsync(Stream stream, CancellationToken ct)
    {
        var sb = new System.Text.StringBuilder();
        var b = new byte[1];
        while (true)
        {
            var read = await stream.ReadAsync(b, ct).ConfigureAwait(false);
            if (read == 0) break;
            var ch = (char)b[0];
            if (ch == '\n') break;
            if (ch != '\r') sb.Append(ch);
        }
        return sb.ToString();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}

public sealed class TorException : Exception
{
    public TorException(string message) : base(message) { }
}