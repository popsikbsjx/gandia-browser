using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace Gandia.Tor;

/// <summary>
/// Реализация протокола SOCKS5 (RFC 1928) поверх TCP-сокета к локальному Tor-демону.
/// Поддерживает только метод аутентификации NoAuth (0x00) и команду CONNECT (0x01).
/// DNS-резолвинг выполняется строго на стороне прокси (адресный тип 0x03 — доменное имя),
/// что исключает утечки DNS на клиенте.
/// </summary>
public sealed class Socks5Stream : Stream
{
    private readonly Socket _socket;
    private readonly Stream _stream;
    private bool _disposed;

    public override bool CanRead => _stream.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => _stream.CanWrite;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    private Socks5Stream(Socket socket, Stream stream)
    {
        _socket = socket;
        _stream = stream;
    }

    public static async Task<Socks5Stream> ConnectAsync(
        EndPoint proxyEndPoint,
        string host,
        int port,
        CancellationToken ct = default)
    {
        var socket = new Socket(proxyEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(proxyEndPoint, ct).ConfigureAwait(false);

        var stream = new NetworkStream(socket, ownsSocket: true);

        try
        {
            // Шаг 1: приветствие — поддерживаем только NoAuth (0x00)
            await WriteAsync(stream, new byte[] { 0x05, 0x01, 0x00 }, ct).ConfigureAwait(false);
            var resp = await ReadExactAsync(stream, 2, ct).ConfigureAwait(false);
            if (resp[0] != 0x05 || resp[1] != 0x00)
                throw new Socks5Exception($"Proxy greeting failed: 0x{resp[0]:X2} 0x{resp[1]:X2}");

            // Шаг 2: CONNECT с доменным именем (0x03) — резолвинг на стороне прокси
            var hostBytes = System.Text.Encoding.UTF8.GetBytes(host);
            if (hostBytes.Length > 255)
                throw new ArgumentException("Host name too long", nameof(host));

            var request = new byte[4 + 1 + hostBytes.Length + 2];
            request[0] = 0x05; // VERSION
            request[1] = 0x01; // CONNECT
            request[2] = 0x00; // RSV
            request[3] = 0x03; // ATYPE = domain name
            request[4] = (byte)hostBytes.Length;
            hostBytes.CopyTo(request, 5);
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(5 + hostBytes.Length), (ushort)port);

            await WriteAsync(stream, request, ct).ConfigureAwait(false);
            var connectResp = await ReadExactAsync(stream, 4, ct).ConfigureAwait(false);
            if (connectResp[0] != 0x05 || connectResp[1] != 0x00)
                throw new Socks5Exception($"CONNECT failed: reply byte 1 = 0x{connectResp[1]:X2}");

            // Пропускаем привязанный адрес прокси (ATYPE + адрес + порт) — не нужен клиенту
            var atype = connectResp[3];
            int skipLen = atype switch
            {
                0x01 => 4, // IPv4
                0x04 => 16, // IPv6
                0x03 => await ReadExactAsync(stream, 1, ct).ConfigureAwait(false)[0], // domain length
                _ => throw new Socks5Exception($"Unknown ATYPE in CONNECT reply: 0x{atype:X2}")
            };
            if (atype == 0x03)
                await ReadExactAsync(stream, skipLen, ct).ConfigureAwait(false); // доменное имя
            await ReadExactAsync(stream, 2, ct).ConfigureAwait(false); // порт

            return new Socks5Stream(socket, stream);
        }
        catch
        {
            stream.Dispose();
            socket.Dispose();
            throw;
        }
    }
    private static async Task WriteAsync(Stream stream, byte[] data, CancellationToken ct)
    {
        await stream.WriteAsync(data, ct).ConfigureAwait(false);
    }

    private static async Task<byte[]> ReadExactAsync(Stream stream, int count, CancellationToken ct)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), ct).ConfigureAwait(false);
            if (read == 0)
                throw new EndOfStreamException("Unexpected end of stream reading SOCKS5 reply");
            offset += read;
        }
        return buffer;
    }

    public override void Flush() => _stream.Flush();

    public override int Read(byte[] buffer, int offset, int count) => _stream.Read(buffer, offset, count);

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        => _stream.ReadAsync(buffer, offset, count, ct);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        => _stream.ReadAsync(buffer, ct);

    public override int ReadByte() => _stream.ReadByte();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => _stream.Write(buffer, offset, count);

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        => _stream.WriteAsync(buffer, offset, count, ct);

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        => _stream.WriteAsync(buffer, ct);

    public override void WriteByte(byte value) => _stream.WriteByte(value);

    protected override void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _stream.Dispose();
                _socket.Dispose();
            }
            _disposed = true;
        }
        base.Dispose(disposing);
    }
}

public sealed class Socks5Exception : Exception
{
    public Socks5Exception(string message) : base(message) { }
}