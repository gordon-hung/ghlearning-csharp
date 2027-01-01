using System.Collections.Frozen;
using System.Collections.Immutable;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Contains*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(ContainsBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(ContainsBenchmarks).Assembly).Run(args);

/// <summary>1,000 個字串的集合，每個都查詢一次。</summary>
public class ContainsBenchmarks
{
    private string[] _keys = [];
    private List<string> _list = [];
    private HashSet<string> _hashSet = [];
    private FrozenSet<string> _frozenSet = [];
    private ImmutableHashSet<string> _immutableHashSet = [];

    [GlobalSetup]
    public void Setup()
    {
        _list = [.. Enumerable.Range(0, 1_000).Select(i => $"product-{i * 7919}")];
        _hashSet = [.. _list];
        _frozenSet = _list.ToFrozenSet();
        _immutableHashSet = [.. _list];
        _keys = [.. _list.Select(key => new string(key.AsSpan()))];   // 內容相同、物件不同的字串
    }

    [Benchmark]
    public int List() => Count(_keys, static (self, key) => self._list.Contains(key));

    [Benchmark(Baseline = true)]
    public int HashSet() => Count(_keys, static (self, key) => self._hashSet.Contains(key));

    [Benchmark]
    public int FrozenSet() => Count(_keys, static (self, key) => self._frozenSet.Contains(key));

    [Benchmark]
    public int ImmutableHashSet() => Count(_keys, static (self, key) => self._immutableHashSet.Contains(key));

    private int Count(string[] keys, Func<ContainsBenchmarks, string, bool> contains)
    {
        int found = 0;
        foreach (string key in keys)
            if (contains(this, key)) found++;
        return found;
    }
}

/// <summary>用 1,000 個字串建立集合。</summary>
[MemoryDiagnoser]
public class CreateSetBenchmarks
{
    private readonly string[] _items = [.. Enumerable.Range(0, 1_000).Select(i => $"product-{i * 7919}")];

    [Benchmark(Baseline = true)]
    public HashSet<string> HashSet() => _items.ToHashSet();

    [Benchmark]
    public FrozenSet<string> FrozenSet() => _items.ToFrozenSet();

    [Benchmark]
    public ImmutableHashSet<string> ImmutableHashSet() => _items.ToImmutableHashSet();
}

/// <summary>一個一個加入 1,000 個整數。</summary>
[MemoryDiagnoser]
public class AddOneByOneBenchmarks
{
    private const int Count = 1_000;

    [Benchmark(Baseline = true)]
    public List<int> List()
    {
        List<int> list = [];
        for (int i = 0; i < Count; i++) list.Add(i);
        return list;
    }

    [Benchmark]
    public ImmutableList<int> ImmutableList_Add()
    {
        ImmutableList<int> list = [];
        for (int i = 0; i < Count; i++) list = list.Add(i);
        return list;
    }

    [Benchmark]
    public ImmutableArray<int> ImmutableArray_Add()
    {
        ImmutableArray<int> array = [];
        for (int i = 0; i < Count; i++) array = array.Add(i);
        return array;
    }

    [Benchmark]
    public ImmutableArray<int> ImmutableArray_Builder()
    {
        ImmutableArray<int>.Builder builder = ImmutableArray.CreateBuilder<int>();
        for (int i = 0; i < Count; i++) builder.Add(i);
        return builder.ToImmutable();
    }
}

/// <summary>走訪 1,000 個整數並加總。</summary>
[MemoryDiagnoser]
public class IterateBenchmarks
{
    private readonly List<int> _list = [.. Enumerable.Range(0, 1_000)];
    private readonly ImmutableArray<int> _immutableArray = [.. Enumerable.Range(0, 1_000)];
    private readonly ImmutableList<int> _immutableList = [.. Enumerable.Range(0, 1_000)];

    [Benchmark(Baseline = true)]
    public int List()
    {
        int sum = 0;
        foreach (int n in _list) sum += n;
        return sum;
    }

    [Benchmark]
    public int ImmutableArray()
    {
        int sum = 0;
        foreach (int n in _immutableArray) sum += n;
        return sum;
    }

    [Benchmark]
    public int ImmutableList()
    {
        int sum = 0;
        foreach (int n in _immutableList) sum += n;
        return sum;
    }

    [Benchmark]
    public int Iterator()
    {
        int sum = 0;
        foreach (int n in Enumerate(_list)) sum += n;
        return sum;
    }

    private static IEnumerable<int> Enumerate(List<int> list)
    {
        foreach (int n in list) yield return n;
    }
}
