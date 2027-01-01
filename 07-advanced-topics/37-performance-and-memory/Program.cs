using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;

// 加上 load 參數時持續製造問題，讓 dotnet-counters、dotnet-trace、dotnet-gcdump 有東西可看
if (args is ["load", .. var rest])
{
    LoadDemo.Run(TimeSpan.FromSeconds(rest is [var seconds] ? int.Parse(seconds) : 60));
    return;
}

// ===== 1. 字串：在迴圈裡用 += =====
Console.WriteLine("== 1. 字串：在迴圈裡用 += ==");
string[] names = [.. Enumerable.Range(0, 1_000).Select(i => $"客戶{i:D4}")];
Print("+= 接 1,000 次", () => JoinWithPlus(names));
Print("StringBuilder", () => JoinWithBuilder(names));
Print("string.Join", () => string.Join(',', names));

// ===== 2. 字串：為了比較或切割，先做一份新的 =====
Console.WriteLine("\n== 2. 字串：多做的那一份 ==");
string code = "ORDER-20270101-000123";
Print("ToLower() 再比較", () => code.ToLower() == "order-20270101-000123");
Print("Equals 忽略大小寫", () => code.Equals("order-20270101-000123", StringComparison.OrdinalIgnoreCase));
Print("Substring 再轉數字", () => int.Parse(code.Substring(15)));
Print("AsSpan 再轉數字", () => int.Parse(code.AsSpan(15)));

// ===== 3. 看不見的配置 =====
Console.WriteLine("\n== 3. 看不見的配置 ==");
List<int> numbers = [.. Enumerable.Range(0, 1_000)];
Print("foreach List<int>", () => SumList(numbers));
Print("foreach IEnumerable<int>", () => SumSequence(numbers));          // 列舉器被裝箱
Print("Lambda 沒有用到外面的變數", () => CountMatches(numbers, static n => n > 500));
Print("Lambda 用到外面的變數", () => CountGreaterThan(numbers, 500));   // 每次都建立一個物件來裝 limit
Print("params object[]", () => CountObjects(numbers[0], numbers[1], numbers[2]));   // 一個陣列，加上三次裝箱
Print("params ReadOnlySpan<int>", () => CountSpan(numbers[0], numbers[1], numbers[2]));
Print("List 沒給容量，加 1,000 個", () => Fill(new List<int>()));
Print("List 先給容量，加 1,000 個", () => Fill(new List<int>(1_000)));

// ===== 4. 插補字串：沒有要用，就不要組 =====
Console.WriteLine("\n== 4. 插補字串 ==");
Logger logger = new() { Enabled = false };
int total = 0;
logger.WriteText($"總和 {Expensive()}");                                  // 先組好字串才呼叫，做白工
Console.WriteLine($"一般的 string 參數，昂貴的計算做了 {total} 次");
total = 0;
logger.Write($"總和 {Expensive()}");                                      // 關閉時連 {} 裡的程式都不執行
Console.WriteLine($"自訂的處理常式，昂貴的計算做了 {total} 次");
char[] line = new char[64];
Print("TryWrite 直接寫進緩衝區", () => line.AsSpan().TryWrite($"第 {12} 筆：{99} 元", out _));
line.AsSpan().TryWrite($"第 {12} 筆：{99} 元", out int written);
Console.WriteLine($"內容：{line.AsSpan(0, written)}");

// ===== 5. 用 Span 查 Dictionary =====
Console.WriteLine("\n== 5. 用 Span 查 Dictionary ==");
string log = string.Join(' ', Enumerable.Repeat("ok ok error ok timeout", 200));
Dictionary<string, int> bySplit = [], bySpan = [];
CountWordsBySplit(log, bySplit);
CountWordsBySpan(log, bySpan);
Console.WriteLine($"結果相同：{bySplit.OrderBy(p => p.Key).SequenceEqual(bySpan.OrderBy(p => p.Key))}，error 出現 {bySpan["error"]} 次");
Print("Split 再查", () => CountWordsBySplit(log, bySplit));
Print("Span 直接查", () => CountWordsBySpan(log, bySpan));

// ===== 6. Memory<T>：要存起來，或跨過 await =====
Console.WriteLine("\n== 6. Memory<T> 與 MemoryPool<T> ==");
Console.WriteLine($"非同步加總：{await SumAsync(new int[] { 1, 2, 3, 4, 5 }.AsMemory(1, 3))}");
IMemoryOwner<byte> owner = MemoryPool<byte>.Shared.Rent(1_000);           // 誰拿到 owner，誰負責 Dispose
Console.WriteLine($"租 1,000，至少有 1,000：{owner.Memory.Length >= 1_000}");
Memory<byte> body = owner.Memory[..1_000];                                // 自己切出要用的長度
await FillAsync(body);
Console.WriteLine($"最後一個位元組：{body.Span[^1]}");
owner.Dispose();
try
{
    _ = owner.Memory;
}
catch (ObjectDisposedException)
{
    Console.WriteLine("歸還之後再取用：ObjectDisposedException");
}

// ===== 7. 一小段，留住一大塊 =====
Console.WriteLine("\n== 7. 一小段，留住一大塊 ==");
(ReadOnlyMemory<char> slice, WeakReference bigOne) = KeepSlice();
(string copy, WeakReference bigTwo) = KeepCopy();
GC.Collect();
Console.WriteLine($"留著切片「{slice}」：200 萬字的原文還在 = {bigOne.IsAlive}");
Console.WriteLine($"留著複本「{copy}」：200 萬字的原文還在 = {bigTwo.IsAlive}");
GC.KeepAlive(slice.Length);

List<int> buffer = [.. Enumerable.Range(0, 100_000)];
buffer.Clear();
int afterClear = buffer.Capacity;
buffer.TrimExcess();
Console.WriteLine($"List.Clear 之後容量還有 {afterClear:N0}，TrimExcess 之後 {buffer.Capacity}");

// ---- 量測 ----

// 先執行一次暖身，再量第二次配置了多少位元組
static void Print<T>(string title, Func<T> action)
{
    action();
    long before = GC.GetAllocatedBytesForCurrentThread();
    action();
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
    Console.WriteLine($"{title}：{bytes:N0} bytes");
}

// ---- 字串 ----

static string JoinWithPlus(string[] items)
{
    string result = "";
    foreach (string item in items) result += item + ",";                 // 每次都複製前面全部的內容
    return result;
}

static string JoinWithBuilder(string[] items)
{
    StringBuilder builder = new();
    foreach (string item in items) builder.Append(item).Append(',');
    return builder.ToString();
}

// ---- 看不見的配置 ----

static int SumList(List<int> items)
{
    int sum = 0;
    foreach (int n in items) sum += n;                                   // 列舉器是 struct，不配置
    return sum;
}

static int SumSequence(IEnumerable<int> items)
{
    int sum = 0;
    foreach (int n in items) sum += n;                                   // 透過介面拿列舉器，struct 被裝箱
    return sum;
}

static int CountMatches(List<int> items, Predicate<int> match)
{
    int count = 0;
    foreach (int n in items) if (match(n)) count++;
    return count;
}

static int CountGreaterThan(List<int> items, int limit) => CountMatches(items, n => n > limit);

static int CountObjects(params object[] items) => items.Length;

static int CountSpan(params ReadOnlySpan<int> items) => items.Length;    // C# 13

static int Fill(List<int> list)
{
    for (int i = 0; i < 1_000; i++) list.Add(i);
    return list.Count;
}

int Expensive() => ++total;

// ---- 字數統計 ----

static int CountWordsBySplit(string text, Dictionary<string, int> counts)
{
    counts.Clear();
    foreach (string word in text.Split(' '))                             // 每個字都是新的字串
        counts[word] = counts.GetValueOrDefault(word) + 1;
    return counts.Count;
}

static int CountWordsBySpan(string text, Dictionary<string, int> counts)
{
    counts.Clear();
    var lookup = counts.GetAlternateLookup<ReadOnlySpan<char>>();        // 用 Span 查以 string 為鍵的字典
    foreach (Range range in text.AsSpan().Split(' '))
    {
        ReadOnlySpan<char> word = text.AsSpan(range);
        lookup.TryGetValue(word, out int count);
        lookup[word] = count + 1;                                        // 第一次出現時才建立字串
    }
    return counts.Count;
}

// ---- Memory<T> ----

static async Task<int> SumAsync(ReadOnlyMemory<int> values)              // 換成 ReadOnlySpan<int> 就不能編譯（CS4012）
{
    int sum = 0;
    for (int i = 0; i < values.Length; i++)
    {
        await Task.Yield();
        sum += values.Span[i];                                           // 要用的時候才取 Span
    }
    return sum;
}

static async Task FillAsync(Memory<byte> destination)
{
    await Task.Yield();
    destination.Span.Fill(7);
}

// ---- 一小段，留住一大塊 ----

[MethodImpl(MethodImplOptions.NoInlining)]
static (ReadOnlyMemory<char>, WeakReference) KeepSlice()
{
    string big = "標題" + new string('x', 2_000_000);
    return (big.AsMemory(0, 2), new WeakReference(big));
}

[MethodImpl(MethodImplOptions.NoInlining)]
static (string, WeakReference) KeepCopy()
{
    string big = "標題" + new string('x', 2_000_000);
    return (big[..2], new WeakReference(big));                           // 對 string 用範圍會複製出新的字串
}

class Logger
{
    public bool Enabled { get; init; }

    public void WriteText(string message)
    {
        if (Enabled) Console.WriteLine(message);
    }

    // "" 表示把這個 Logger 本身傳給處理常式的建構函式
    public void Write([InterpolatedStringHandlerArgument("")] LogHandler message)
    {
        if (Enabled) Console.WriteLine(message.ToString());
    }
}

[InterpolatedStringHandler]
ref struct LogHandler
{
    private readonly StringBuilder? _builder;

    public LogHandler(int literalLength, int formattedCount, Logger logger, out bool shouldAppend)
    {
        shouldAppend = logger.Enabled;                                   // false：後面的 Append 都不會執行
        _builder = shouldAppend ? new StringBuilder(literalLength) : null;
    }

    public void AppendLiteral(string value) => _builder!.Append(value);

    public void AppendFormatted<T>(T value) => _builder!.Append(value);

    public override string ToString() => _builder?.ToString() ?? "";
}

/// <summary>故意有兩個問題：組報表時大量配置字串，以及只增不減的快取。</summary>
static class LoadDemo
{
    private static readonly Dictionary<string, Customer> s_cache = [];

    public static void Run(TimeSpan duration)
    {
        Console.WriteLine($"執行 {duration.TotalSeconds} 秒，行程識別碼 {Environment.ProcessId}");
        DateTime end = DateTime.UtcNow + duration;
        while (DateTime.UtcNow < end)
        {
            BuildReport();
            RememberCustomer(Guid.NewGuid().ToString());                 // 鍵永遠不同，所以快取只增不減
            Thread.Sleep(1);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int BuildReport()
    {
        string report = "";
        for (int i = 0; i < 300; i++) report += i + ",";
        return report.Length;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RememberCustomer(string id) => s_cache[id] = new Customer(id, new byte[1_000]);
}

record Customer(string Id, byte[] Photo);
