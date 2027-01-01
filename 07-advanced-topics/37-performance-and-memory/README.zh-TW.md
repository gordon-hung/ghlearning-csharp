# 第 37 章：效能與記憶體：找出並減少多餘的配置

[English](README.md) ｜ 繁體中文

程式變慢或記憶體一直增加時，直覺常常猜錯地方。這一章示範完整的流程：先量測，找出是哪個方法在配置記憶體、什麼東西一直沒有被回收，再用合適的寫法修改，最後量一次確認真的有效。

前置知識：[第 34 章 記憶體回收](../34-garbage-collection/README.zh-TW.md)（世代、LOH、工作站與伺服器 GC、背景 GC）、[第 36 章 Span、ref struct 與 stackalloc](../36-span-and-stackalloc/README.zh-TW.md)（`Span<T>`、`stackalloc`、`ArrayPool<T>`）。這兩章講過的內容，這裡不再重複。

### 重點摘要

- 先量測再修改，只改**常常執行**的地方；每改一處就再量一次
- 「配置太多」和「一直沒有回收」是兩種問題，要用不同的工具找
- `dotnet-trace` 的 `gc-verbose` 設定檔找出誰在配置；比較兩份 `dotnet-gcdump` 找出什麼一直增加
- 最常見的多餘配置是字串：迴圈裡的 `+=`、為了比較而 `ToLower()`、`Split` 出大量小字串
- Lambda 用到外面的變數、透過介面走訪、`params object[]`，都可能默默配置物件；實際有沒有，以 Release 的量測為準
- `Memory<T>` 可以存起來、可以跨 `await`；租來的記憶體，拿到 `IMemoryOwner<T>` 的人負責歸還

### 觀念講解

**比喻：** 改善效能像節省家裡的水費。看到帳單變貴就把所有水龍頭換掉，很花錢又不一定有用。要先看水表（`dotnet-counters`）確認真的用太多，再一間一間找是哪裡在用（`dotnet-trace`）。另一種情況是水塔的水位只升不降，那是有東西堵住排不掉（`dotnet-gcdump`），關水龍頭沒有用。

#### 流程

1. **訂目標**：例如「95% 的請求在 200 毫秒內完成」。沒有目標，就不知道什麼時候可以停。
2. **看症狀**：用 `dotnet-counters` 看配置速度、回收次數、堆積大小。
3. **找出位置**：依症狀選工具，見下一節。
4. **改一處**，用 BenchmarkDotNet 比較改之前和之後。
5. **回到整個程式再量一次**，沒有改善就還原。難讀的程式碼要有效果才值得留下。

官方文件也強調：這些技巧只有用在常常執行的路徑才有意義。每天執行一次的程式少配置 1 MB，沒有人感覺得到。

#### 找出問題：實際走一次

範例加上 `load` 參數，會故意製造兩個問題：組報表時大量配置字串，以及快取只增不減。先在一個終端機執行：

```
dotnet run -c Release -- load 60
```

**第一步，看症狀。** 在第二個終端機執行：

```
dotnet-counters monitor --name 37-performance-and-memory --counters System.Runtime
```

以下是執行幾秒後某一秒的部分數值（改用 `collect --format csv` 存檔取得）：

```
dotnet.gc.heap.total_allocated (By / 1 sec)                                     22667392
dotnet.gc.collections ({collection} / 1 sec)[gc.heap.generation=gen0]           2
dotnet.gc.last_collection.heap.size (By)[gc.heap.generation=gen2]               658624
```

這個程式每一圈都會休息，每秒仍配置約 22 MB。

怎麼讀：

| 看到 | 可能是 | 下一步 |
| --- | --- | --- |
| `total_allocated` 很高、第 0 代回收很頻繁 | 配置太多短命的物件 | `dotnet-trace` 找誰在配置 |
| 第 2 代的大小在每次回收後仍一直增加 | 有東西一直被留住 | `dotnet-gcdump` 找是什麼 |
| 第 2 代回收很頻繁 | 反覆配置大陣列（LOH） | `ArrayPool<T>`，見[第 34 章](../34-garbage-collection/README.zh-TW.md) |
| 都正常，但是很慢 | 不是記憶體的問題 | `dotnet-trace` 看時間，見[第 49 章](../49-observability/README.zh-TW.md) |

**第二步，誰在配置？** `gc-verbose` 設定檔會對配置取樣：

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

單獨使用這個設定檔時，百分比是事件的比例，不是時間。98.69% 都來自 `BuildReport`，就從它開始改。

**第三步，什麼一直增加？** 隔一段時間各抓一份，比較**數量**：

```
dotnet-gcdump collect --name 37-performance-and-memory -o first.gcdump
dotnet-gcdump collect --name 37-performance-and-memory -o second.gcdump
dotnet-gcdump report second.gcdump
```

| | 第一份 | 第二份 |
| --- | ---: | ---: |
| 整個堆積 | 1,061,954 bytes | 5,634,746 bytes |
| `Customer` 的數量 | 719 | 4,333 |
| 約 1 KB 的 `byte[]` 數量 | 720 | 4,334 |

只看一份很難判斷，大的不一定有問題；兩份之間一直增加的才是線索。`report` 列出的是單一物件的大小，所以要自己乘上數量。要看是誰留住它們，用 Visual Studio 或 PerfView 開啟 `.gcdump`，或用 `dotnet-dump` 的 `gcroot`（見[第 49 章](../49-observability/README.zh-TW.md)）。`dotnet-gcdump` 會觸發一次第 2 代回收，在正式環境要留意。

#### 字串：最常見的來源

字串不能修改，每次「改」都是做一份新的。

- **迴圈裡用 `+=`**：每次都把前面的內容全部複製一遍，範例接 1,000 次配置了 7 MB。用 `string.Join` 或 `StringBuilder`。
- **為了忽略大小寫而 `ToLower()`**：多做一份只為了比較。用 `Equals(..., StringComparison.OrdinalIgnoreCase)`，也不會受文化特性影響。
- **切出來只為了轉成數字**：`int.Parse` 等方法可以直接收 `ReadOnlySpan<char>`。
- **用切出來的字查字典**：.NET 9 起，`GetAlternateLookup<ReadOnlySpan<char>>()` 可以直接用 Span 查以字串為鍵的 `Dictionary` 或 `HashSet`，範例第 5 段從 41,624 bytes 降到 104 bytes。

只接兩三個、不在迴圈裡的字串，用 `+` 或插補字串就好，編譯器會一次接完。

#### 插補字串：沒有要用，就不要組

`logger.WriteText($"總和 {Expensive()}")` 就算日誌關閉，也會先執行 `Expensive()` 並組好字串，再交給方法丟掉。

參數型別改成**插補字串處理常式**，編譯器會先問它「要不要組」，不要的話連 `{}` 裡的程式都不執行，範例第 4 段從 1 次變成 0 次。`Debug.Assert` 就是這樣做的。自己寫的機會不多；寫日誌時用 `ILogger` 的訊息範本或 `[LoggerMessage]`（見[第 43 章](../43-generic-host/README.zh-TW.md)）。

`span.TryWrite($"...")` 也是一種處理常式，把結果直接寫進你準備的緩衝區，不產生新字串。

#### 看不見的配置

| 寫法 | 為什麼可能配置 | 改法 |
| --- | --- | --- |
| Lambda 用到外面的變數 | 要一個物件裝變數，再加一個委派 | 放在常執行的迴圈外面；加上 `static` 讓編譯器幫你檢查 |
| 透過 `IEnumerable<T>` 走訪 `List<T>` | 列舉器是 `struct`，轉成介面時裝箱 | 常執行的方法，參數直接寫 `List<T>` 或 `ReadOnlySpan<T>` |
| `params object[]` | 一個陣列，加上每個數字的裝箱 | `params ReadOnlySpan<T>`（C# 13） |
| `List<T>` 一直加到變大 | 裝滿就換一個兩倍大的陣列 | 知道數量時先給容量 |
| 很少真的等待的 `async` 方法 | 每次回傳新的 `Task<T>` | `ValueTask<T>`（見[第 27 章](../../05-asynchronous-programming/27-advanced-async/README.zh-TW.md)） |

這些都很小，一般程式不必在意。而且 JIT 越來越聰明：.NET 10 起，確定不會離開方法的小陣列、委派、列舉器等，可能直接放在堆疊上（下面的量測就看得到）。所以**以 Release 的量測結果為準**，不要只看程式碼猜。

把 `class` 改成 `struct` 也是常見的方法，代價是複製，取捨見[第 10 章](../../02-fundamentals/10-records-and-structs/README.zh-TW.md)。

#### `Memory<T>` 與 `MemoryPool<T>`

`Span<T>` 只能活在堆疊上，所以不能當 `async` 方法的參數（CS4012），也不能存進欄位。這時用 `Memory<T>`，要讀寫時才取 `.Span`。

| 情況 | 用 |
| --- | --- |
| 同步方法的參數 | `ReadOnlySpan<T>`；要寫入才用 `Span<T>` |
| `async` 方法的參數，或要存起來 | `ReadOnlyMemory<T>`；要寫入才用 `Memory<T>` |
| 方法裡暫時借一塊，用完就還 | `ArrayPool<T>` |
| 借來的記憶體要交給別人負責歸還 | `MemoryPool<T>`，用 `IMemoryOwner<T>` 表示誰負責 |

`IMemoryOwner<T>` 的規則：拿到它的人**要嘛 `Dispose`，要嘛交給別人，只能選一個**。交出去或歸還之後就不能再用；範例歸還後再取用，得到 `ObjectDisposedException`。但如果先把 `Memory<T>` 存起來，歸還後再用它**不一定會有例外**，可能讀到別人的資料，所以要自己確定沒有人還在用。

租到的長度和 `ArrayPool<T>` 一樣是「至少」，要自己切出需要的部分。

#### 記憶體只增不減

GC 只回收沒有人指著的物件。「忘記放手」的常見原因：

- **沒有上限的快取**：靜態的 `Dictionary` 一直加。用有大小上限和到期時間的快取（見[第 48 章](../48-caching-and-resilience/README.zh-TW.md)）。
- **訂閱了事件卻沒有取消**：見[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)。
- **留著一小段切片**：`Memory<T>` 指著原本的資料，所以範例第 7 段只留 2 個字，200 萬字的原文就不能回收。要長期保存就複製一份。
- **`Clear()` 之後的 `List<T>`**：內容清掉了，陣列還在。之後不再需要那麼大，就呼叫 `TrimExcess()`。

#### 量測結果

量測環境：Intel Core i7-12700、Windows 11、.NET 11.0.1，完整報告見[量測專案](../../benchmarks/37-performance-and-memory-benchmarks/README.zh-TW.md)。

| 把字串接成一個 | 5 個 | 配置 | 1,000 個 | 配置 |
| --- | ---: | ---: | ---: | ---: |
| `+=` | 66 ns | 336 B | 708 μs | 7,032,000 B |
| `StringBuilder` | 106 ns（1.61 倍） | 440 B | 7.4 μs（0.010 倍） | 31,128 B |
| `string.Join` | 36 ns（0.55 倍） | 96 B | 5.8 μs（0.008 倍） | 14,024 B |

| 其他改法 | 改之前 | 改之後 |
| --- | ---: | ---: |
| 忽略大小寫：`ToLower()` → `OrdinalIgnoreCase` | 43.6 ns、64 B | 8.8 ns、0 |
| 1,000 個字的字數統計：`Split` → 用 Span 查字典 | 35.0 μs、41,624 B | 24.2 μs、104 B |
| 格式化數字：新字串 → `TryWrite` | 67.1 ns、56 B | 52.4 ns、0 |

| 走訪與過濾 1,000 個整數 | 時間 | 配置 |
| --- | ---: | ---: |
| `foreach` 走訪 `List<int>` | 597 ns | 0 |
| `foreach` 走訪 `IEnumerable<int>` | 806 ns | 0 |
| `FindAll`，Lambda 沒有用到外面的變數 | 1,828 ns | 4,304 B |
| `FindAll`，Lambda 用到外面的變數 | 1,920 ns | 4,328 B |

- **`StringBuilder` 不是永遠比較快**：接 5 個時比 `+=` 慢 61%，接 1,000 個時快將近 100 倍。已經有一個集合時，`string.Join` 兩種都最好。
- **用猜的會猜錯**：透過介面走訪，在範例（Debug）裡配置了 40 bytes，在 Release 裡是 0，因為 JIT 把列舉器放在堆疊上；不過時間仍多了 35%。用到外面變數的 Lambda 在 Release 也只多 24 bytes，不是範例的 80 bytes。
- **先改影響最大的**：`FindAll` 的 4 KB 幾乎都是結果清單本身，把 Lambda 改成 `static` 只省下其中的 24 bytes。

### 範例程式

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

執行結果：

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

位元組數以 64 位元、Debug 組態的 .NET 11.0.1 為準；Release 組態或其他版本可能更少。

### 常見錯誤

- **沒有量就開始改**：花很多時間改到不重要的地方，程式還變得難讀。
- **用 Debug 組態比較速度**：沒有最佳化，結論可能相反。用 BenchmarkDotNet 和 Release。
- **記憶體用得多就認為有問題**：GC 會依可用的記憶體決定什麼時候回收，用得多不等於洩漏。看回收**之後**的大小是不是一直增加。
- **用 `GC.Collect()` 解決記憶體問題**：還被指著的物件一樣收不掉。
- **所有字串都改用 `StringBuilder`**：只接幾個時反而比較慢，見量測結果。
- **忘記 `Dispose` `IMemoryOwner<T>`**：記憶體沒有還回去，就失去租用的意義。

### 資料來源與延伸閱讀

- [Microsoft Learn：減少記憶體配置（效能工程）](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/performance/)（先量測、只用在常執行的路徑）
- [Microsoft Learn：撰寫自訂字串插補處理常式](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/performance/interpolated-string-handler)
- [Microsoft Learn：Memory<T> 與 Span<T> 使用方針](https://learn.microsoft.com/zh-tw/dotnet/standard/memory-and-spans/memory-t-usage-guidelines)（擁有者與使用者的十條規則）
- [Microsoft Learn：MemoryPool<T> 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.buffers.memorypool-1)
- [Microsoft Learn：使用 StringBuilder 類別](https://learn.microsoft.com/zh-tw/dotnet/standard/base-types/stringbuilder)、[使用字串的最佳做法](https://learn.microsoft.com/zh-tw/dotnet/standard/base-types/best-practices-strings)
- [Microsoft Learn：Dictionary<TKey,TValue>.GetAlternateLookup 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.generic.dictionary-2.getalternatelookup)
- [Microsoft Learn：dotnet-trace](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-trace)（`gc-verbose` 設定檔）、[dotnet-gcdump](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-gcdump)、[dotnet-counters](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-counters)
- [Microsoft Learn：偵錯記憶體流失](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/debug-memory-leak)、[記憶體回收和效能](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/performance)
- [Microsoft Learn：.NET 10 執行階段的新功能](https://learn.microsoft.com/zh-tw/dotnet/core/whats-new/dotnet-10/runtime)（小陣列與委派的堆疊配置）

以上連結皆於 2027-01-01 實際開啟確認。三個診斷工具（11.0.756701）的輸出，是在 Windows 11 上對這一章的範例實際執行的結果，為了排版省略了部分欄位；沒有在 Linux、容器或正式環境的負載下測試，也沒有實際用 Visual Studio 或 PerfView 開啟這些檔案。編譯錯誤 CS4012 在 repo 外的暫存專案確認過。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/37-performance-and-memory
dotnet run
```

---

[← 上一章](../36-span-and-stackalloc/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../38-dictionary-vs-concurrent-dictionary/README.zh-TW.md)
