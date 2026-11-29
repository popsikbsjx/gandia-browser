using System.Buffers;
using BenchmarkDotNet.Attributes;
using Gandia.Core.Memory;

namespace Gandia.PerformanceTests;

[MemoryDiagnoser]
[SimpleJob]
public class PooledBufferBenchmark
{
    [Params(64, 1024, 65536)]
    public int BufferSize;

    [Benchmark(Baseline = true)]
    public byte[] AllocateNew()
    {
        return new byte[BufferSize];
    }

    [Benchmark]
    public PooledBuffer RentFromPool()
    {
        var buf = PooledBuffer.Rent(BufferSize);
        buf.SetLength(BufferSize);
        buf.Dispose();
        return buf;
    }

    [Benchmark]
    public byte[] ArrayPoolDirect()
    {
        var buf = ArrayPool<byte>.Shared.Rent(BufferSize);
        ArrayPool<byte>.Shared.Return(buf);
        return buf;
    }
}