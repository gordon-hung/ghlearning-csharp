using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Join*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(JoinBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(JoinBenchmarks).Assembly).Run(args);

/// <summary>把多個字串接成一個。</summary>
[MemoryDiagnoser]
public class JoinBenchmarks
{
    private string[] _items = [];

    [Params(5, 1_000)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup() => _items = [.. Enumerable.Range(0, Count).Select(i => $"客戶{i:D4}")];

    [Benchmark(Baseline = true)]
    public string PlusEquals()
    {
        string result = "";
        foreach (string item in _items) result += item + ",";
        return result;
    }

    [Benchmark]
    public string Builder()
    {
        StringBuilder builder = new();
        foreach (string item in _items) builder.Append(item).Append(',');
        return builder.ToString();
    }

    [Benchmark]
    public string Join() => string.Join(',', _items);
}

/// <summary>比較兩個只有大小寫不同的字串。</summary>
[MemoryDiagnoser]
public class IgnoreCaseBenchmarks
{
    private readonly string _left = "ORDER-20270101-000123";
    private readonly string _right = "order-20270101-000123";

    [Benchmark(Baseline = true)]
    public bool ToLowerThenCompare() => _left.ToLower() == _right.ToLower();

    [Benchmark]
    public bool OrdinalIgnoreCase() => _left.Equals(_right, StringComparison.OrdinalIgnoreCase);
}

/// <summary>計算一段 1,000 個字的文字裡，每個字出現幾次。</summary>
[MemoryDiagnoser]
public class WordCountBenchmarks
{
    private readonly string _text = string.Join(' ', Enumerable.Repeat("ok ok error ok timeout", 200));
    private readonly Dictionary<string, int> _counts = [];

    [Benchmark(Baseline = true)]
    public int Split()
    {
        _counts.Clear();
        foreach (string word in _text.Split(' '))
            _counts[word] = _counts.GetValueOrDefault(word) + 1;
        return _counts.Count;
    }

    [Benchmark]
    public int SpanLookup()
    {
        _counts.Clear();
        var lookup = _counts.GetAlternateLookup<ReadOnlySpan<char>>();
        foreach (Range range in _text.AsSpan().Split(' '))
        {
            ReadOnlySpan<char> word = _text.AsSpan(range);
            lookup.TryGetValue(word, out int count);
            lookup[word] = count + 1;
        }
        return _counts.Count;
    }
}

/// <summary>把數字格式化成文字：產生新字串，或寫進既有的緩衝區。</summary>
[MemoryDiagnoser]
public class FormatBenchmarks
{
    private readonly char[] _buffer = new char[64];
    private readonly int _id = 12;
    private readonly decimal _amount = 99.5m;

    [Benchmark(Baseline = true)]
    public string NewString() => $"第 {_id} 筆：{_amount:F2} 元";

    [Benchmark]
    public int TryWrite()
    {
        _buffer.AsSpan().TryWrite($"第 {_id} 筆：{_amount:F2} 元", out int written);
        return written;
    }
}

/// <summary>看不見的配置：同一份清單，走訪與過濾的不同寫法。</summary>
[MemoryDiagnoser]
public class HiddenAllocationBenchmarks
{
    private readonly List<int> _numbers = [.. Enumerable.Range(0, 1_000)];
    private readonly int _limit = 500;

    [Benchmark(Baseline = true)]
    public int ForeachList()
    {
        int sum = 0;
        foreach (int n in _numbers) sum += n;
        return sum;
    }

    [Benchmark]
    public int ForeachInterface() => SumSequence(_numbers);

    [Benchmark]
    public int CapturingLambda()
    {
        int limit = _limit;
        return _numbers.FindAll(n => n > limit).Count;
    }

    [Benchmark]
    public int StaticLambda() => _numbers.FindAll(static n => n > 500).Count;

    private static int SumSequence(IEnumerable<int> items)
    {
        int sum = 0;
        foreach (int n in items) sum += n;
        return sum;
    }
}
