using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Key*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(KeyLookupBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(KeyLookupBenchmarks).Assembly).Run(args);

/// <summary>在 1,000 個鍵的 HashSet 裡查詢 1,000 次，比較鍵的型別。</summary>
[MemoryDiagnoser]
public class KeyLookupBenchmarks
{
    private const int Count = 1_000;
    private readonly HashSet<PlainKey> _plain = [];
    private readonly HashSet<RecordStructKey> _recordStruct = [];
    private readonly HashSet<RecordClassKey> _recordClass = [];

    [GlobalSetup]
    public void Setup()
    {
        for (int i = 0; i < Count; i++)
        {
            _plain.Add(new PlainKey(i, "TW"));
            _recordStruct.Add(new RecordStructKey(i, "TW"));
            _recordClass.Add(new RecordClassKey(i, "TW"));
        }
    }

    [Benchmark]
    public int PlainStruct()
    {
        int found = 0;
        for (int i = 0; i < Count; i++)
            if (_plain.Contains(new PlainKey(i, "TW"))) found++;
        return found;
    }

    [Benchmark(Baseline = true)]
    public int RecordStruct()
    {
        int found = 0;
        for (int i = 0; i < Count; i++)
            if (_recordStruct.Contains(new RecordStructKey(i, "TW"))) found++;
        return found;
    }

    [Benchmark]
    public int RecordClass()
    {
        int found = 0;
        for (int i = 0; i < Count; i++)
            if (_recordClass.Contains(new RecordClassKey(i, "TW"))) found++;
        return found;
    }
}

/// <summary>呼叫 1,000 次不會內嵌的方法，比較傳遞大小不同的 struct 與 class。</summary>
public class PassingBenchmarks
{
    private const int Count = 1_000;
    private Small _small = new() { A = 1, B = 2 };
    private Large _large = new() { First = 1, Last = 2 };
    private readonly LargeClass _class = new() { First = 1, Last = 2 };

    [Benchmark(Baseline = true)]
    public long Small_16Bytes()
    {
        long sum = 0;
        for (int i = 0; i < Count; i++) sum += Add(_small);
        return sum;
    }

    [Benchmark]
    public long Large_128Bytes()
    {
        long sum = 0;
        for (int i = 0; i < Count; i++) sum += Add(_large);
        return sum;
    }

    [Benchmark]
    public long Large_128Bytes_In()
    {
        long sum = 0;
        for (int i = 0; i < Count; i++) sum += AddIn(in _large);
        return sum;
    }

    [Benchmark]
    public long Class_128Bytes()
    {
        long sum = 0;
        for (int i = 0; i < Count; i++) sum += Add(_class);
        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Add(Small value) => value.A + value.B;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Add(Large value) => value.First + value.Last;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long AddIn(in Large value) => value.First + value.Last;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Add(LargeClass value) => value.First + value.Last;
}

// 沒有自己寫 Equals 與 GetHashCode，使用 ValueType 提供的版本
public readonly struct PlainKey(int id, string region)
{
    public int Id { get; } = id;
    public string Region { get; } = region;
}

public readonly record struct RecordStructKey(int Id, string Region);

public sealed record RecordClassKey(int Id, string Region);

public struct Small
{
    public long A;
    public long B;
}

[InlineArray(14)]
public struct Padding
{
    private long _element;
}

public struct Large
{
    public long First;
    public Padding Middle;
    public long Last;
}

public sealed class LargeClass
{
    public long First;
    public Padding Middle;
    public long Last;
}
