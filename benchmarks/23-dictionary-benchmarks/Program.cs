using System.Collections.Concurrent;
using System.Collections.Frozen;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Count*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(SingleThreadBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(SingleThreadBenchmarks).Assembly).Run(args);

/// <summary>單執行緒：新增、查詢、Count、ToArray（1,000 筆資料）。</summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class SingleThreadBenchmarks
{
    private const int Size = 1_000;
    private Dictionary<int, int> _dictionary = null!;
    private ConcurrentDictionary<int, int> _concurrent = null!;
    private FrozenDictionary<int, int> _frozen = null!;

    [GlobalSetup]
    public void Setup()
    {
        _dictionary = Enumerable.Range(0, Size).ToDictionary(i => i, i => i);
        _concurrent = new ConcurrentDictionary<int, int>(_dictionary);
        _frozen = _dictionary.ToFrozenDictionary();
    }

    // ---- 新增 1,000 筆 ----
    [Benchmark(Baseline = true), BenchmarkCategory("Add")]
    public Dictionary<int, int> Add_Dictionary()
    {
        var d = new Dictionary<int, int>();
        for (int i = 0; i < Size; i++) d[i] = i;
        return d;
    }

    [Benchmark, BenchmarkCategory("Add")]
    public ConcurrentDictionary<int, int> Add_ConcurrentDictionary()
    {
        var d = new ConcurrentDictionary<int, int>();
        for (int i = 0; i < Size; i++) d[i] = i;
        return d;
    }

    // ---- 查詢 1,000 次 ----
    [Benchmark(Baseline = true), BenchmarkCategory("Lookup")]
    public long Lookup_Dictionary()
    {
        long sum = 0;
        for (int i = 0; i < Size; i++) if (_dictionary.TryGetValue(i, out int v)) sum += v;
        return sum;
    }

    [Benchmark, BenchmarkCategory("Lookup")]
    public long Lookup_ConcurrentDictionary()
    {
        long sum = 0;
        for (int i = 0; i < Size; i++) if (_concurrent.TryGetValue(i, out int v)) sum += v;
        return sum;
    }

    [Benchmark, BenchmarkCategory("Lookup")]
    public long Lookup_FrozenDictionary()
    {
        long sum = 0;
        for (int i = 0; i < Size; i++) if (_frozen.TryGetValue(i, out int v)) sum += v;
        return sum;
    }

    // ---- 讀 Count 一次 ----
    [Benchmark(Baseline = true), BenchmarkCategory("Count")]
    public int Count_Dictionary() => _dictionary.Count;

    [Benchmark, BenchmarkCategory("Count")]
    public int Count_ConcurrentDictionary() => _concurrent.Count;   // 會鎖住所有分段

    [Benchmark, BenchmarkCategory("Count")]
    public bool IsEmpty_ConcurrentDictionary() => _concurrent.IsEmpty;

    // ---- 複製出一份快照 ----
    [Benchmark(Baseline = true), BenchmarkCategory("ToArray")]
    public KeyValuePair<int, int>[] ToArray_Dictionary() => _dictionary.ToArray();

    [Benchmark, BenchmarkCategory("ToArray")]
    public KeyValuePair<int, int>[] ToArray_ConcurrentDictionary() => _concurrent.ToArray();
}

/// <summary>多執行緒：4 條執行緒同時對 10 個 key 累加，每條 10,000 次。</summary>
[MemoryDiagnoser]
public class ConcurrentWriteBenchmarks
{
    private const int Threads = 4;
    private const int Increments = 10_000;
    private const int Operations = Threads * Increments;
    private static readonly string[] Keys = Enumerable.Range(0, 10).Select(i => $"k{i}").ToArray();
    private static readonly ParallelOptions Options = new() { MaxDegreeOfParallelism = Threads };

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int DictionaryWithLock()
    {
        var counts = new Dictionary<string, int>();
        var gate = new Lock();
        Parallel.For(0, Threads, Options, _ =>
        {
            for (int i = 0; i < Increments; i++)
            {
                string key = Keys[i % Keys.Length];
                lock (gate)
                {
                    counts.TryGetValue(key, out int current);
                    counts[key] = current + 1;
                }
            }
        });
        return counts.Count;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int ConcurrentDictionaryAddOrUpdate()
    {
        var counts = new ConcurrentDictionary<string, int>();
        Parallel.For(0, Threads, Options, _ =>
        {
            for (int i = 0; i < Increments; i++)
                counts.AddOrUpdate(Keys[i % Keys.Length], 1, (_, old) => old + 1);
        });
        return counts.Count;
    }
}
