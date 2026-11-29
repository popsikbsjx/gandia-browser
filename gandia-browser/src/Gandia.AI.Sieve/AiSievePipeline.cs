using System.Buffers.Binary;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Gandia.Core.Crypto;
using Gandia.Core.Memory;
using Gandia.Core.Models;
using Gandia.Core.Network;
using Gandia.Tor;

namespace Gandia.AI.Sieve;

/// <summary>
/// Клиентский обработчик «просеивания» трафика.
/// Принимает исходящий HttpRequestMessage, очищает локальные заголовки,
/// упаковывает запрос для отправки на NoAuth-узел, получает очищенный ответ,
/// а также предоставляет стриминг ответов ИИ-чата в UI.
/// </summary>
public sealed class AiSievePipeline : IDisposable, IAsyncDisposable
{
    private readonly TorNetworkHandler _tor;
    private readonly NoAuthNodeDiscovery _discovery;
    private readonly EphemeralSession _session;
    private readonly NoAuthNodeInfo _currentNode;
    private bool _disposed;

    public NoAuthNodeInfo CurrentNode => _currentNode;

    public AiSievePipeline(TorNetworkHandler tor, NoAuthNodeDiscovery discovery)
    {
        _tor = tor;
        _discovery = discovery;
        _session = new EphemeralSession();
        _currentNode = discovery.FindBestNodeAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Основной конвейер просеивания: «грязный песок» → «речной песок».
    /// </summary>
    public async Task<HttpResponseMessage> SieveAsync(HttpRequestMessage request, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(AiSievePipeline));
        ct.ThrowIfCancellationRequested();

        var targetHost = request.RequestUri?.Host ?? string.Empty;
        var normalizedHeaders = HeadersNormalizer.NormalizeRequestHeaders(
            ExtractHeaders(request), targetHost);

        byte[]? bodyBytes = null;
        if (request.Content != null)
        {
            bodyBytes = await request.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        }

        var sieveRequest = new SieveRequest
        {
            Method = request.Method.Method,
            Scheme = request.RequestUri?.Scheme ?? "https",
            Host = targetHost,
            Path = request.RequestUri?.AbsolutePath ?? "/",
            Query = request.RequestUri?.Query ?? string.Empty,
            Headers = new Dictionary<string, string>(normalizedHeaders, StringComparer.OrdinalIgnoreCase),
            BodyBase64Url = bodyBytes != null ? Convert.ToBase64String(bodyBytes) : string.Empty
        };

        var packet = new SievePacket
        {
            Type = PacketType.HttpRequest,
            SessionId = Convert.ToHexString(_session.PublicKey).ToLowerInvariant(),
            Nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)),
            ProofOfWork = _discovery.GeneratePowToken(_currentNode.DisplayId),
            Payload = JsonSerializer.SerializeToUtf8Bytes(sieveRequest, SievePacketContext.Default.SieveRequest)
        };

        var encryptedPayload = EncryptPayload(packet.Payload);

        var wirePacket = new SievePacket
        {
            Version = packet.Version,
            Type = packet.Type,
            SessionId = packet.SessionId,
            Nonce = packet.Nonce,
            ProofOfWork = packet.ProofOfWork,
            TimestampUtcTicks = packet.TimestampUtcTicks,
            Payload = encryptedPayload
        };

        var wireBytes = JsonSerializer.SerializeToUtf8Bytes(wirePacket, SievePacketContext.Default.SievePacket);
        var responseBytes = await SendToNoAuthNodeAsync(wireBytes, ct).ConfigureAwait(false);
        var responsePacket = JsonSerializer.Deserialize(responseBytes, SievePacketContext.Default.SievePacket)
            ?? throw new InvalidOperationException("Empty response from NoAuth node");

        if (responsePacket.Type == PacketType.Error)
        {
            var errorText = Encoding.UTF8.GetString(responsePacket.Payload);
            throw new HttpRequestException($"NoAuth node error: {errorText}");
        }

        var decryptedPayload = DecryptPayload(responsePacket.Payload);
        var sieveResponse = JsonSerializer.Deserialize(decryptedPayload, SievePacketContext.Default.SieveResponse)
            ?? throw new InvalidOperationException("Failed to deserialize sieve response");

        var httpResponse = new HttpResponseMessage((HttpStatusCode)sieveResponse.StatusCode)
        {
            ReasonPhrase = sieveResponse.ReasonPhrase,
            RequestMessage = request
        };

        foreach (var kv in sieveResponse.Headers)
        {
            if (!BlockedResponseHeaders.Contains(kv.Key))
            {
                httpResponse.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
            }
        }

        var responseBody = Convert.FromBase64String(sieveResponse.BodyBase64Url);
        httpResponse.Content = new ByteArrayContent(responseBody);
        httpResponse.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        return httpResponse;
    }
    /// <summary>
    /// Стриминг ответов ИИ-ассистента в UI.
    /// Запрос идет по тому же анонимному туннелю на NoAuth-узел.
    /// </summary>
    public async IAsyncEnumerable<string> StreamAiAssistantAsync(
        string prompt,
        string contextUrl,
        string mode,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(AiSievePipeline));

        var aiQuery = new AiQuery
        {
            Prompt = prompt,
            ContextUrl = contextUrl,
            Mode = mode
        };

        var packet = new SievePacket
        {
            Type = PacketType.AiQuery,
            SessionId = Convert.ToHexString(_session.PublicKey).ToLowerInvariant(),
            Nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)),
            ProofOfWork = _discovery.GeneratePowToken(_currentNode.DisplayId),
            Payload = JsonSerializer.SerializeToUtf8Bytes(aiQuery, SievePacketContext.Default.AiQuery)
        };

        var encryptedPayload = EncryptPayload(packet.Payload);
        var wirePacket = new SievePacket
        {
            Version = packet.Version,
            Type = packet.Type,
            SessionId = packet.SessionId,
            Nonce = packet.Nonce,
            ProofOfWork = packet.ProofOfWork,
            Payload = encryptedPayload
        };

        var wireBytes = JsonSerializer.SerializeToUtf8Bytes(wirePacket, SievePacketContext.Default.SievePacket);
        var responseBytes = await SendToNoAuthNodeAsync(wireBytes, ct).ConfigureAwait(false);

        var responsePacket = JsonSerializer.Deserialize(responseBytes, SievePacketContext.Default.SievePacket)
            ?? throw new InvalidOperationException("Empty AI response from NoAuth node");

        var decrypted = DecryptPayload(responsePacket.Payload);
        var aiResponse = JsonSerializer.Deserialize(decrypted, SievePacketContext.Default.AiResponse)
            ?? throw new InvalidOperationException("Failed to deserialize AI response");

        var text = aiResponse.Text;
        var chunkSize = 64;
        for (var i = 0; i < text.Length; i += chunkSize)
        {
            ct.ThrowIfCancellationRequested();
            var end = Math.Min(i + chunkSize, text.Length);
            yield return text.AsSpan(i, end - i).ToString();
            await Task.Delay(20, ct).ConfigureAwait(false);
        }
    }

    private IDictionary<string, string> ExtractHeaders(HttpRequestMessage request)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var hv in request.Headers)
        {
            dict[hv.Key] = string.Join(",", hv.Value);
        }
        if (request.Content != null)
        {
            foreach (var hv in request.Content.Headers)
            {
                dict[hv.Key] = string.Join(",", hv.Value);
            }
        }
        return dict;
    }

    private byte[] EncryptPayload(byte[] payload)
    {
        using var aes = AesGcm.Create();
        var nonce = RandomNumberGenerator.GetBytes(12);
        var key = _session.DeriveSymmetricKey(payload);
        var ciphertext = new byte[payload.Length + 16];
        aes.Encrypt(key, nonce, payload, ciphertext);
        var result = new byte[nonce.Length + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, nonce.Length);
        Buffer.BlockCopy(ciphertext, 0, result, nonce.Length, ciphertext.Length);
        return result;
    }

    private byte[] DecryptPayload(byte[] encrypted)
    {
        var ciphertext = encrypted.AsSpan(12);
        using var aes = AesGcm.Create();
        var key = _session.DeriveSymmetricKey(ciphertext.ToArray());
        var plaintext = new byte[ciphertext.Length - 16];
        aes.Decrypt(key, encrypted.AsSpan(0, 12), ciphertext, plaintext);
        return plaintext;
    }

    private async Task<byte[]> SendToNoAuthNodeAsync(byte[] payload, CancellationToken ct)
    {
        using var stream = await Socks5Stream.ConnectAsync(
            new DnsEndPoint("127.0.0.1", 9050),
            _currentNode.OnionAddress,
            _currentNode.Port,
            ct).ConfigureAwait(false);

        var lengthBytes = BinaryPrimitives.GetUInt32BytesBigEndian((uint)payload.Length);
        await stream.WriteAsync(lengthBytes, ct).ConfigureAwait(false);
        await stream.WriteAsync(payload, ct).ConfigureAwait(false);

        var lenBuffer = new byte[4];
        await stream.ReadExactlyAsync(lenBuffer, ct).ConfigureAwait(false);
        var responseLength = BinaryPrimitives.ReadUInt32BigEndian(lenBuffer);

        var response = new byte[responseLength];
        await stream.ReadExactlyAsync(response, ct).ConfigureAwait(false);
        return response;
    }

    private static readonly HashSet<string> BlockedResponseHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "set-cookie", "x-powered-by", "server", "via", "x-aspnet-version"
    };

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _session.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        Dispose();
        await Task.CompletedTask;
    }
}