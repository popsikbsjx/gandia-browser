namespace Gandia.Core.Network;

/// <summary>
/// Абстракция NoAuth-узла «Сито». Позволяет заменить реальную реализацию
/// на заглушку в тестах без привязки к сетевому стеку.
/// </summary>
public interface ISieveNode : IAsyncDisposable
{
    string OnionAddress { get; }
    int Port { get; }
    bool IsConnected { get; }

    ValueTask ConnectAsync(CancellationToken ct = default);
    ValueTask<SievePacket> SendRequestAsync(SievePacket request, CancellationToken ct = default);
    IAsyncEnumerable<SievePacket> StreamAiAsync(string prompt, string contextUrl, string mode, CancellationToken ct = default);
}