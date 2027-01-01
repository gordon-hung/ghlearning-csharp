# Chapter 37: Performance and memory: finding and reducing needless allocations

English ｜ [繁體中文](README.zh-TW.md)

When a program gets slow or its memory keeps growing, intuition often points at the wrong place. This chapter walks through the whole process: measure first, find which method allocates and what is never reclaimed, change it with a suitable technique, and measure again to confirm that it helped.

Background: [Chapter 34 Garbage collection](../34-garbage-collection/README.md) (generations, LOH, workstation and server GC, background GC), [Chapter 36 Span, ref struct and stackalloc](../36-span-and-stackalloc/README.md) (`Span<T>`, `stackalloc`, `ArrayPool<T>`). What those chapters cover isn't repeated here.

### At a glance

- Measure before changing anything, change only code that **runs often**, and measure again after every change
- "Allocates too much" and "is never reclaimed" are two different problems that need different tools
- The `gc-verbose` profile of `dotnet-trace` shows who allocates; comparing two `dotnet-gcdump` files shows what keeps growing
- The most common needless allocations are strings: `+=` in a loop, `ToLower()` just to compare, many small strings from `Split`
- Lambdas that use outside variables, iterating through an interface, and `params object[]` can all allocate quietly; a Release measurement tells you whether they really do
- `Memory<T>` can be stored and can cross an `await`; whoever holds the `IMemoryOwner<T>` of rented memory must return it

### Concepts

**Analogy:** improving performance is like cutting a water bill. Replacing every tap when the bill goes up is expensive and may not help. First read the meter (`dotnet-counters`) to confirm you're using too much, then check room by room where it goes (`dotnet-trace`). If instead the level in the tank only rises, something is blocking the drain (`dotnet-gcdump`), and turning off taps won't help.

#### The process

1. **Set a goal**, such as "95% of requests finish within 200 milliseconds". Without one you don't know when to stop.
2. **Look at the symptoms** with `dotnet-counters`: allocation rate, number of collections, heap size.
3. **Find the place** with the tool that fits the symptom; see the next section.
4. **Change one thing**, and compare before and after with BenchmarkDotNet.
5. **Measure the whole program again**, and revert if it didn't improve. Code that's harder to read has to earn its place.

The official documentation also stresses that these techniques only matter on paths that run often. Nobody notices a program that runs once a day allocating 1 MB less.

#### Finding the problem: a real run

With the `load` argument, the example creates two problems on purpose: building a report allocates lots of strings, and a cache only grows. Run it in one terminal:

```
dotnet run -c Release -- load 60
```

**Step 1: the symptoms.** In a second terminal:

```
dotnet-counters monitor --name 37-performance-and-memory --counters System.Runtime
```

Some of the values from one second, a few seconds into the run (saved with `collect --format csv`):

```
dotnet.gc.heap.total_allocated (By / 1 sec)                                     22667392
dotnet.gc.collections ({collection} / 1 sec)[gc.heap.generation=gen0]           2
dotnet.gc.last_collection.heap.size (By)[gc.heap.generation=gen2]               658624
```

The program sleeps in every round, yet it allocates about 22 MB per second.

How to read it:

| You see | It may be | Next |
| --- | --- | --- |
| high `total_allocated`, frequent gen 0 collections | too many short-lived objects | `dotnet-trace` to see who allocates |
| gen 2 still grows after every collection | something is being kept | `dotnet-gcdump` to see what |
| frequent gen 2 collections | large arrays allocated again and again (LOH) | `ArrayPool<T>`, see [Chapter 34](../34-garbage-collection/README.md) |
| all normal, but slow | not a memory problem | `dotnet-trace` for time, see [Chapter 49](../49-observability/README.md) |

**Step 2: who allocates?** The `gc-verbose` profile samples allocations:

```
dotnet-trace collect --name 37-performance-and-memory --profile gc-verbose --duration 00:00:00:05 -o alloc.nettrace
dotnet-trace report alloc.nettrace topN -n 3
```

```
Top 3 Functions (Exclusive)                                                  Inclusive           Exclusive
1. 37-performance-and-memory!LoadDemo.BuildReport()                          98.69%              98.69%
2. 37-performance-and-memory!LoadDemo.RememberCustomer(class System.Strin    1.31%               1%
3. __Canon].Resize(int32,bool)                                               0.31%               0.31%
```

With this profile alone, the percentages are shares of events, not of time. 98.69% come from `BuildReport`, so start there.

**Step 3: what keeps growing?** Take two, some time apart, and compare the **counts**:

```
dotnet-gcdump collect --name 37-performance-and-memory -o first.gcdump
dotnet-gcdump collect --name 37-performance-and-memory -o second.gcdump
dotnet-gcdump report second.gcdump
```

| | First | Second |
| --- | ---: | ---: |
| Whole heap | 1,061,954 bytes | 5,634,746 bytes |
| Number of `Customer` | 719 | 4,333 |
| Number of `byte[]` of about 1 KB | 720 | 4,334 |

One dump is hard to judge, because big isn't necessarily wrong; what grows between two is the clue. `report` lists the size of a single object, so multiply by the count yourself. To see what keeps them alive, open the `.gcdump` in Visual Studio or PerfView, or use `gcroot` in `dotnet-dump` (see [Chapter 49](../49-observability/README.md)). `dotnet-gcdump` triggers a gen 2 collection, so take care in production.

#### Strings: the most common source

Strings can't be changed, so every "change" makes a new one.

- **`+=` in a loop** copies everything so far each time; joining 1,000 items in the example allocates 7 MB. Use `string.Join` or `StringBuilder`.
- **`ToLower()` to ignore case** makes a copy only to compare it. Use `Equals(..., StringComparison.OrdinalIgnoreCase)`, which also doesn't depend on the culture.
- **Cutting out a piece only to parse it**: `int.Parse` and similar methods take a `ReadOnlySpan<char>` directly.
- **Looking up a dictionary with a piece of text**: since .NET 9, `GetAlternateLookup<ReadOnlySpan<char>>()` looks up a `Dictionary` or `HashSet` with string keys by span. Section 5 goes from 41,624 bytes to 104.

For two or three strings outside a loop, `+` or an interpolated string is fine; the compiler joins them in one go.

#### Interpolated strings: don't build what nobody reads

`logger.WriteText($"總和 {Expensive()}")` runs `Expensive()` and builds the string even when logging is off, and then the method throws it away.

If the parameter is an **interpolated string handler** instead, the compiler first asks it "should I build this?", and if not, even the code in `{}` doesn't run: section 4 goes from 1 call to 0. `Debug.Assert` works this way. You'll rarely write one yourself; for logging, use message templates with `ILogger` or `[LoggerMessage]` (see [Chapter 43](../43-generic-host/README.md)).

`span.TryWrite($"...")` is another handler. It writes the result straight into a buffer you provide, without creating a string.

#### Hidden allocations

| Code | Why it may allocate | Instead |
| --- | --- | --- |
| a lambda that uses an outside variable | an object to hold the variable, plus a delegate | keep it out of hot loops; add `static` and the compiler checks for you |
| iterating a `List<T>` through `IEnumerable<T>` | the enumerator is a `struct` and is boxed as an interface | in methods that run often, take `List<T>` or `ReadOnlySpan<T>` |
| `params object[]` | an array, plus boxing each number | `params ReadOnlySpan<T>` (C# 13) |
| a `List<T>` that keeps growing | when full, it moves to an array twice the size | give the capacity if you know the count |
| an `async` method that rarely waits | a new `Task<T>` each time | `ValueTask<T>` (see [Chapter 27](../../05-asynchronous-programming/27-advanced-async/README.md)) |

These are all small, and most programs needn't care. The JIT also keeps getting smarter: since .NET 10, small arrays, delegates and enumerators that are certain not to leave the method may go on the stack (the measurements below show it). So **trust a Release measurement** rather than guessing from the code.

Turning a `class` into a `struct` is another common step, at the price of copying; see [Chapter 10](../../02-fundamentals/10-records-and-structs/README.md).

#### `Memory<T>` and `MemoryPool<T>`

A `Span<T>` can only live on the stack, so it can't be a parameter of an `async` method (CS4012) or be stored in a field. Use `Memory<T>` there, and take its `.Span` only when reading or writing.

| Situation | Use |
| --- | --- |
| parameter of a synchronous method | `ReadOnlySpan<T>`; `Span<T>` only for writing |
| parameter of an `async` method, or kept for later | `ReadOnlyMemory<T>`; `Memory<T>` only for writing |
| borrowed inside a method and returned right away | `ArrayPool<T>` |
| borrowed memory that someone else will return | `MemoryPool<T>`, with `IMemoryOwner<T>` showing who is responsible |

The rule for `IMemoryOwner<T>`: whoever has it must **either `Dispose` it or hand it over, but not both**. After that it can't be used; in the example, using it after returning it throws `ObjectDisposedException`. But if you stored the `Memory<T>` earlier, using it after the return **may not throw** and can read someone else's data, so it's up to you to make sure nobody is still using it.

As with `ArrayPool<T>`, the length you get is "at least", so slice off the part you need.

#### Memory that only grows

The GC only reclaims objects that nothing points to. Common ways to forget to let go:

- **A cache without a limit**: a static `Dictionary` that only gains entries. Use a cache with a size limit and expiration (see [Chapter 48](../48-caching-and-resilience/README.md)).
- **Subscribing to an event without unsubscribing**: see [Chapter 29](../../06-csharp-concepts/29-delegates-and-events/README.md).
- **Keeping a small slice**: a `Memory<T>` points at the original data, so in section 7, keeping 2 characters keeps a text of 2 million. Make a copy to keep it long term.
- **A `List<T>` after `Clear()`**: the contents are gone but the array stays. If you won't need that size again, call `TrimExcess()`.

#### Measurements

Measured on an Intel Core i7-12700, Windows 11, .NET 11.0.1. The full reports are in the [benchmark project](../../benchmarks/37-performance-and-memory-benchmarks/README.md).

| Joining strings into one | 5 items | Allocated | 1,000 items | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `+=` | 66 ns | 336 B | 708 μs | 7,032,000 B |
| `StringBuilder` | 106 ns (1.61×) | 440 B | 7.4 μs (0.010×) | 31,128 B |
| `string.Join` | 36 ns (0.55×) | 96 B | 5.8 μs (0.008×) | 14,024 B |

| Other changes | Before | After |
| --- | ---: | ---: |
| ignoring case: `ToLower()` → `OrdinalIgnoreCase` | 43.6 ns, 64 B | 8.8 ns, 0 |
| counting 1,000 words: `Split` → dictionary lookup by span | 35.0 μs, 41,624 B | 24.2 μs, 104 B |
| formatting numbers: new string → `TryWrite` | 67.1 ns, 56 B | 52.4 ns, 0 |

| Iterating and filtering 1,000 integers | Time | Allocated |
| --- | ---: | ---: |
| `foreach` over `List<int>` | 597 ns | 0 |
| `foreach` over `IEnumerable<int>` | 806 ns | 0 |
| `FindAll`, lambda without outside variables | 1,828 ns | 4,304 B |
| `FindAll`, lambda with an outside variable | 1,920 ns | 4,328 B |

- **`StringBuilder` isn't always faster**: for 5 items it's 61% slower than `+=`; for 1,000 it's almost 100 times faster. If you already have a collection, `string.Join` is best in both cases.
- **Guesses go wrong**: iterating through the interface allocates 40 bytes in the example (Debug) but 0 in Release, because the JIT puts the enumerator on the stack; it still takes 35% longer. The lambda with an outside variable also costs only 24 extra bytes in Release, not the 80 in the example.
- **Change what matters most first**: almost all of `FindAll`'s 4 KB is the result list itself, and making the lambda `static` saves only 24 bytes of it.

### Example code

```csharp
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
```

Output:

```
== 1. 字串：在迴圈裡用 += ==
+= 接 1,000 次：7,032,000 bytes
StringBuilder：31,128 bytes
string.Join：14,024 bytes

== 2. 字串：多做的那一份 ==
ToLower() 再比較：64 bytes
Equals 忽略大小寫：0 bytes
Substring 再轉數字：40 bytes
AsSpan 再轉數字：0 bytes

== 3. 看不見的配置 ==
foreach List<int>：0 bytes
foreach IEnumerable<int>：40 bytes
Lambda 沒有用到外面的變數：0 bytes
Lambda 用到外面的變數：80 bytes
params object[]：120 bytes
params ReadOnlySpan<int>：0 bytes
List 沒給容量，加 1,000 個：8,424 bytes
List 先給容量，加 1,000 個：4,056 bytes

== 4. 插補字串 ==
一般的 string 參數，昂貴的計算做了 1 次
自訂的處理常式，昂貴的計算做了 0 次
TryWrite 直接寫進緩衝區：0 bytes
內容：第 12 筆：99 元

== 5. 用 Span 查 Dictionary ==
結果相同：True，error 出現 200 次
Split 再查：41,624 bytes
Span 直接查：104 bytes

== 6. Memory<T> 與 MemoryPool<T> ==
非同步加總：9
租 1,000，至少有 1,000：True
最後一個位元組：7
歸還之後再取用：ObjectDisposedException

== 7. 一小段，留住一大塊 ==
留著切片「標題」：200 萬字的原文還在 = True
留著複本「標題」：200 萬字的原文還在 = False
List.Clear 之後容量還有 100,000，TrimExcess 之後 0
```

Byte counts are for 64-bit .NET 11.0.1 in the Debug configuration; Release or other versions may allocate less.

What the output shows, section by section:

- **Section 1**: `+=` allocates 7 MB for 1,000 items, `StringBuilder` and `string.Join` only kilobytes.
- **Section 2**: lowering the case and cutting out a piece each make a string; the other two don't allocate.
- **Section 3**: the same work with and without the hidden allocation.
- **Section 4**: with an ordinary `string` parameter the expensive call runs once although logging is off; with the handler it runs 0 times.
- **Section 5**: both ways count the same, but looking up by span only allocates the distinct words.
- **Section 6**: memory passed across `await`; the rented block is at least as long as requested, and using the owner after `Dispose` throws.
- **Section 7**: a 2-character slice keeps the whole text alive, a copy doesn't; `Clear` keeps the capacity and `TrimExcess` gives it back.

### Common mistakes

- **Changing code without measuring**: lots of time goes into places that don't matter, and the code gets harder to read.
- **Comparing speed in Debug**: nothing is optimized, and the conclusion may be the opposite. Use BenchmarkDotNet and Release.
- **Assuming high memory use is a problem**: the GC decides when to collect based on available memory, so high use isn't a leak. Check whether the size **after** collections keeps growing.
- **Fixing memory with `GC.Collect()`**: objects that are still referenced can't be reclaimed anyway.
- **Using `StringBuilder` for every string**: for a few pieces it's slower; see the measurements.
- **Forgetting to `Dispose` an `IMemoryOwner<T>`**: the memory isn't returned, and renting loses its point.

### Sources and further reading

- [Microsoft Learn: Reduce memory allocations (performance engineering)](https://learn.microsoft.com/dotnet/csharp/advanced-topics/performance/) (measure first; only for hot paths)
- [Microsoft Learn: Write a custom string interpolation handler](https://learn.microsoft.com/dotnet/csharp/advanced-topics/performance/interpolated-string-handler)
- [Microsoft Learn: Memory<T> and Span<T> usage guidelines](https://learn.microsoft.com/dotnet/standard/memory-and-spans/memory-t-usage-guidelines) (ten rules for owners and consumers)
- [Microsoft Learn: MemoryPool<T> class](https://learn.microsoft.com/dotnet/api/system.buffers.memorypool-1)
- [Microsoft Learn: Using the StringBuilder class](https://learn.microsoft.com/dotnet/standard/base-types/stringbuilder), [Best practices for comparing strings](https://learn.microsoft.com/dotnet/standard/base-types/best-practices-strings)
- [Microsoft Learn: Dictionary<TKey,TValue>.GetAlternateLookup method](https://learn.microsoft.com/dotnet/api/system.collections.generic.dictionary-2.getalternatelookup)
- [Microsoft Learn: dotnet-trace](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-trace) (the `gc-verbose` profile), [dotnet-gcdump](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-gcdump), [dotnet-counters](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-counters)
- [Microsoft Learn: Debug a memory leak](https://learn.microsoft.com/dotnet/core/diagnostics/debug-memory-leak), [Garbage collection and performance](https://learn.microsoft.com/dotnet/standard/garbage-collection/performance)
- [Microsoft Learn: What's new in the .NET 10 runtime](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10/runtime) (stack allocation of small arrays and delegates)

All links were opened and checked on 2027-01-01. The output of the three diagnostic tools (11.0.756701) comes from running them against this chapter's example on Windows 11, with some columns left out for layout. They weren't tested on Linux, in containers or under production load, and the files weren't opened in Visual Studio or PerfView. The compile error CS4012 was confirmed in a scratch project outside the repository.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/37-performance-and-memory
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../36-span-and-stackalloc/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../38-dictionary-vs-concurrent-dictionary/README.md)
