using System.Buffers;

namespace Gandia.Core.Memory;

/// <summary>
/// Обёртка над ArrayPool<byte>.Shared для работы с сетевыми буферами без аллокаций GC.
/// Реализует IDisposable для возврата буфера в пул по окончании использования.
/// </summary>
public sealed class PooledBuffer : IDisposable
{
    private byte[] _buffer;
    private int _length;
    private bool _disposed;

    public int Length => _length;
    public Span<byte> Span => _buffer.AsSpan(0, _length);
    public ReadOnlySpan<byte> ReadOnlySpan => _buffer.AsSpan(0, _length);

    private PooledBuffer(byte[] buffer, int length)
    {
        _buffer = buffer;
        _length = length;
    }

    public static PooledBuffer Rent(int minimumLength)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(minimumLength);
        return new PooledBuffer(buffer, 0);
    }

    public void SetLength(int length)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(PooledBuffer));
        if (length < 0 || length > _buffer.Length)
            throw new ArgumentOutOfRangeException(nameof(length));
        _length = length;
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(PooledBuffer));
        if (_length + data.Length > _buffer.Length)
        {
            var old = _buffer;
            _buffer = ArrayPool<byte>.Shared.Rent(Math.Max(_length + data.Length, _buffer.Length * 2));
            old.AsSpan(0, _length).CopyTo(_buffer);
            ArrayPool<byte>.Shared.Return(old);
        }
        data.CopyTo(_buffer.AsSpan(_length));
        _length += data.Length;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            ArrayPool<byte>.Shared.Return(_buffer);
            _disposed = true;
        }
    }
}