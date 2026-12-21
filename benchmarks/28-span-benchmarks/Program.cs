using System.Buffers;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *CsvSum*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(CsvSumBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(CsvSumBenchmarks).Assembly).Run(args);

/// <summary>把一行逗號分隔的 100 個數字加總：string.Split 對照 ReadOnlySpan 的 Split。</summary>
[MemoryDiagnoser]
public class CsvSumBenchmarks
{
    private readonly string _line = string.Join(",", Enumerable.Range(1, 100));

    [Benchmark(Baseline = true)]
    public int StringSplit()
    {
        int total = 0;
        foreach (string part in _line.Split(','))
        {
            total += int.Parse(part);
        }
        return total;
    }

    [Benchmark]
    public int SpanSplit()
    {
        ReadOnlySpan<char> text = _line;
        int total = 0;
        foreach (Range part in text.Split(','))
        {
            total += int.Parse(text[part]);
        }
        return total;
    }
}

/// <summary>需要一塊暫存緩衝區時：new 陣列、stackalloc、ArrayPool。</summary>
[MemoryDiagnoser]
public class TempBufferBenchmarks
{
    [Params(64, 1024)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int NewArray()
    {
        Span<byte> buffer = new byte[Size];
        return Fill(buffer);
    }

    [Benchmark]
    public int StackAlloc()
    {
        Span<byte> buffer = stackalloc byte[Size];
        return Fill(buffer);
    }

    [Benchmark]
    public int RentFromArrayPool()
    {
        byte[] rented = ArrayPool<byte>.Shared.Rent(Size);
        try
        {
            return Fill(rented.AsSpan(0, Size));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static int Fill(Span<byte> buffer)
    {
        buffer.Fill(1);
        return buffer[^1] + buffer.Length;
    }
}
