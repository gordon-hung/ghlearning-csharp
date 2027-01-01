# 第 38 章：Dictionary 與 ConcurrentDictionary

[English](README.md) ｜ 繁體中文

兩個都是「用 key 找 value」的字典，差別在於能不能讓多條執行緒同時改。選錯的代價不一樣：單執行緒用 `ConcurrentDictionary` 只是慢一點，多執行緒用 `Dictionary` 卻可能讓資料壞掉。

前置知識：[第 24 章 Dictionary 與 LINQ](../../04-linq/24-dictionary-and-linq/README.zh-TW.md)、[第 26 章 async/await](../../05-asynchronous-programming/26-async-await/README.zh-TW.md)。

### 重點摘要

- `Dictionary<TKey, TValue>`：沒有鎖，單執行緒寫入最快；多執行緒只讀是安全的，只要有人寫就可能壞掉
- `ConcurrentDictionary<TKey, TValue>`：讀取不上鎖、寫入用分段鎖；提供 `TryAdd`、`TryRemove`、`TryUpdate`、`GetOrAdd`、`AddOrUpdate` 等原子操作
- 「先檢查再動作」的競態，以及 `GetOrAdd` 的 factory 可能執行多次、要用 `Lazy<T>` 處理的情況
- 列舉、`Count`、`Keys`、`Values`、`ToArray` 的行為與成本
- 怎麼選：`Dictionary`、`FrozenDictionary`、`ConcurrentDictionary`，以及什麼時候還是得自己 `lock`

### 觀念講解

**比喻：** `Dictionary` 是一本只有一個人在寫的筆記本，寫得最快；兩個人同時搶著寫同一頁，字就會疊在一起，甚至把頁面撕破。`ConcurrentDictionary` 是銀行的多個櫃台：查詢不用排隊（讀取不上鎖），辦理存提款時每個櫃台各自排隊（分段鎖），不同櫃台可以同時辦。

#### Dictionary：單執行緒寫入最快，多執行緒要小心

- **沒有任何鎖**，所以單執行緒下寫入最快；查詢則和 `ConcurrentDictionary` 差不多（見下方「用 BenchmarkDotNet 量測的結果」）。
- **多執行緒「只讀」是安全的**：只要沒有任何執行緒在修改，多條執行緒同時查詢沒有問題。
- **只要有一條執行緒在寫，就可能壞掉**：新增元素時可能要搬家（擴充內部陣列），別的執行緒剛好在讀或寫，就會看到改到一半的內部結構。結果可能是：
  - 丟出例外：`IndexOutOfRangeException`，或 `InvalidOperationException`（.NET 偵測到內部狀態已經損壞）
  - 數值錯誤或遺失：兩條執行緒同時「讀出 5、加 1、寫回 6」，其中一次加法就不見了
  - 無窮迴圈：內部的鏈結被改成繞圈，查詢時永遠走不完，CPU 卡在 100%。這在 .NET Framework 很有名；現在的 .NET 會偵測大部分這種情況並改丟 `InvalidOperationException`，但不保證每次都偵測得到
- **多執行緒要寫，就自己包 `lock`**：所有讀和寫都要放進同一把鎖，一次只讓一條執行緒進來。

#### ConcurrentDictionary：為多執行緒設計

- **讀取不上鎖**：`TryGetValue`、索引子讀取都不用等鎖，讀多寫少時效率很好。
- **寫入用分段鎖**：內部分成好幾段，每段各有一把鎖。改到不同段的兩條執行緒可以同時進行，不會全部排成一列。
- **原子操作**：下面這些方法會把「檢查」和「修改」合成一步，中間不會被別的執行緒插隊：

| 方法 | 做什麼 |
| --- | --- |
| `TryAdd(key, value)` | key 不存在才新增，回傳是否成功，不會覆蓋 |
| `TryRemove(key, out value)` | 存在才移除，並拿到被移除的值 |
| `TryUpdate(key, newValue, comparisonValue)` | 目前的值等於 `comparisonValue` 才改成 `newValue` |
| `GetOrAdd(key, valueFactory)` | 有就拿現有的，沒有就建立並加入 |
| `AddOrUpdate(key, addValue, updateFactory)` | 沒有就加入，有就用目前的值算出新值 |

- **列舉不會丟例外，但不是快照**：`foreach` 的同時別人（甚至自己）在新增、刪除都不會出錯，但走訪過程中可能看到、也可能看不到這些變化。需要固定不變的一份資料，就用 `ToArray()`。
- **`Count`、`Keys`、`Values`、`ToArray` 很貴**：它們要得到一致的結果，必須一次鎖住所有分段，等於讓所有寫入暫停。在迴圈或熱門路徑上反覆呼叫，會拖慢整個程式。量測結果：讀一次 `Count` 約 231 ns，`IsEmpty` 只要約 2.4 ns。

#### 「先檢查再動作」的競態

```csharp
if (!checkThenAct.ContainsKey("config"))          // 先檢查……
    checkThenAct["config"] = CreateExpensive();   // ……再動作：兩步之間別人也通過了檢查
```

即使用的是 `ConcurrentDictionary`，`ContainsKey` 和指定各自是安全的，合起來卻不是：好幾條執行緒可能同時通過檢查，各自建立物件，後寫入的蓋掉先寫入的，每條執行緒拿到的物件還可能不一樣。改用 `GetOrAdd`，「沒有才加入」就變成一個原子操作。

同樣的道理，`dict[key] = dict[key] + 1` 也是「先讀再寫」兩步。要累加就用 `AddOrUpdate(key, 1, (_, old) => old + 1)`。

#### GetOrAdd 的 factory 可能執行多次

`GetOrAdd(key, valueFactory)` 為了不讓鎖握太久，**factory 是在鎖外面執行的**。多條執行緒同時發現 key 不存在時，每一條都可能各自執行一次 factory；最後只有一個結果會被存進去，大家拿到的也都是那一個，但 factory 已經跑了好幾次。

factory 便宜又沒有副作用時，這沒有關係。如果它很昂貴（連資料庫、讀大檔案）或有副作用（寄信、扣款），就改存 `Lazy<T>`：

```csharp
var lazy = new ConcurrentDictionary<string, Lazy<string>>();
string value = lazy.GetOrAdd("config", _ => new Lazy<string>(CreateExpensive)).Value;
```

建立 `Lazy<T>` 物件本身很便宜，就算多建了幾個也只有一個會被存進字典；真正昂貴的 `CreateExpensive` 要等呼叫 `.Value` 才執行，而 `Lazy<T>` 預設保證只執行一次。`AddOrUpdate` 的 update factory 也一樣在鎖外執行，可能被重試。

#### 用 BenchmarkDotNet 量測的結果

下面的數字出自 [`benchmarks/38-dictionary-benchmarks`](../../benchmarks/38-dictionary-benchmarks/README.zh-TW.md) 用 BenchmarkDotNet 在 Release 組態、.NET 11 上量測的報告：[單執行緒報告](../../benchmarks/38-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md)、[多執行緒寫入報告](../../benchmarks/38-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md)。量測用的機器與 .NET 版本記錄在報告開頭；換一台機器絕對時間會不同，重點看倍數。

| 操作 | `Dictionary` | `ConcurrentDictionary` | 說明 |
| --- | --- | --- | --- |
| 新增 1,000 筆 | 7.11 μs，配置 73,168 B | 38.06 μs（5.37 倍），配置 149,096 B | 寫入要上鎖，每筆資料也多配置記憶體 |
| 查詢 1,000 次（`TryGetValue`） | 1.64 μs | 1.29 μs（0.79 倍） | 讀取不上鎖，查詢並不比較慢；`FrozenDictionary` 只要 0.53 μs（0.32 倍） |
| 讀一次 `Count` | 0.97 ns（只是讀一個欄位） | 230.6 ns（237 倍） | 要鎖住所有分段；`IsEmpty` 只要 2.4 ns |
| `ToArray` | 0.86 μs | 1.30 μs（1.52 倍） | 同樣要鎖住所有分段 |
| 4 條執行緒同時累加（每次） | 70.7 ns（`Dictionary` + `lock`） | 41.4 ns（`AddOrUpdate`，0.59 倍） | 多條執行緒寫入時，分段鎖比一把大鎖更有效率 |

所以 `Dictionary` 在單執行緒的優勢主要在寫入：快 5 倍多、配置的記憶體少一半。單純查詢時兩者差不多，這份報告裡 `ConcurrentDictionary` 甚至略快；建好後只讀的資料，`FrozenDictionary` 又快了 2～3 倍。多執行緒寫入的數字受競爭程度影響很大，每次量測會有落差，但 `AddOrUpdate` 都比 `Dictionary` 加 `lock` 快。

#### 怎麼選

| 情況 | 選擇 |
| --- | --- |
| 只有一條執行緒使用 | `Dictionary` |
| 建好之後只讀、不再修改（例如啟動時載入的設定、代碼表） | `Dictionary`，或 .NET 8 起的 `FrozenDictionary`（建立時多花一點時間，換來更快的讀取；和唯讀、不可變集合的差別見[第 13 章](../../02-fundamentals/13-iterators-and-collections/README.zh-TW.md)） |
| 多條執行緒同時讀寫，每次操作只牽涉一個 key | `ConcurrentDictionary` |
| 一次操作要同時改好幾個 key，而且必須保持一致（例如轉帳） | 自己 `lock`，`ConcurrentDictionary` 也幫不上忙 |

`ConcurrentDictionary` 只保證「單一操作」是原子的。轉帳要「A 減 100、B 加 100」，兩步之間別的執行緒會看到錢暫時不見；要讓這兩步看起來像一步，就得把它們和讀取放進同一把鎖。

### 範例程式

範例分成八段，用 8 條執行緒同時起跑，讓競態更容易出現。

```csharp
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Diagnostics;

const int Threads = 8;

// ===== 1. 單執行緒：Dictionary 最快 =====
Console.WriteLine("== 1. 單執行緒：新增並讀取 100 萬筆 ==");
var sw = Stopwatch.StartNew();
var plain = new Dictionary<int, int>();
for (int i = 0; i < 1_000_000; i++) plain[i] = i;
long sum1 = 0;
for (int i = 0; i < 1_000_000; i++) sum1 += plain[i];
Console.WriteLine($"Dictionary：          {sw.ElapsedMilliseconds,5} ms");

sw.Restart();
var concurrent = new ConcurrentDictionary<int, int>();
for (int i = 0; i < 1_000_000; i++) concurrent[i] = i;
long sum2 = 0;
for (int i = 0; i < 1_000_000; i++) sum2 += concurrent[i];
Console.WriteLine($"ConcurrentDictionary：{sw.ElapsedMilliseconds,5} ms（多了鎖與額外配置，單執行緒下比較慢）");

// ===== 2. 多執行緒同時寫：Dictionary 會壞 =====
Console.WriteLine("\n== 2. 8 條執行緒同時對 10 個 key 各加 1，共 80 萬次 ==");
const int Increments = 100_000;
long expected = (long)Threads * Increments;

var unsafeCounts = new Dictionary<string, int>();
Exception? firstError = null;
var unsafeRun = Task.Run(() =>
{
    RunOnThreads(Threads, t =>
    {
        try
        {
            for (int i = 0; i < Increments; i++)
            {
                string key = $"k{i % 10}";
                unsafeCounts.TryGetValue(key, out int current);
                unsafeCounts[key] = current + 1;      // 沒有鎖：讀和寫之間別人也在改
            }
        }
        catch (Exception e)
        {
            Interlocked.CompareExchange(ref firstError, e, null);
        }
    });
});
if (!unsafeRun.Wait(TimeSpan.FromSeconds(10)))
{
    Console.WriteLine("Dictionary（沒加鎖）：10 秒內沒跑完，內部結構可能已經壞掉而卡住");
}
else if (firstError is not null)
{
    Console.WriteLine($"Dictionary（沒加鎖）：丟出例外 {firstError.GetType().Name}：{firstError.Message}");
}
else
{
    long total = 0;
    foreach (var pair in unsafeCounts) total += pair.Value;
    Console.WriteLine($"Dictionary（沒加鎖）：預期 {expected}，實際 {total}，key 數 {unsafeCounts.Count}");
}

var lockedCounts = new Dictionary<string, int>();
var gate = new Lock();
RunOnThreads(Threads, t =>
{
    for (int i = 0; i < Increments; i++)
    {
        string key = $"k{i % 10}";
        lock (gate)                                   // 自己包 lock：一次只有一條執行緒能進來
        {
            lockedCounts.TryGetValue(key, out int current);
            lockedCounts[key] = current + 1;
        }
    }
});
Console.WriteLine($"Dictionary + lock：    預期 {expected}，實際 {lockedCounts.Values.Sum()}");

var safeCounts = new ConcurrentDictionary<string, int>();
RunOnThreads(Threads, t =>
{
    for (int i = 0; i < Increments; i++)
    {
        safeCounts.AddOrUpdate($"k{i % 10}", 1, (_, old) => old + 1);   // 原子操作
    }
});
Console.WriteLine($"ConcurrentDictionary + AddOrUpdate：預期 {expected}，實際 {safeCounts.Values.Sum()}");

var notAtomic = new ConcurrentDictionary<string, int>();
RunOnThreads(Threads, t =>
{
    for (int i = 0; i < Increments; i++)
    {
        string key = $"k{i % 10}";
        notAtomic[key] = notAtomic.GetValueOrDefault(key) + 1;   // 讀、寫各自安全，但合起來不是原子
    }
});
Console.WriteLine($"ConcurrentDictionary + 讀了再寫：預期 {expected}，實際 {notAtomic.Values.Sum()}");

// ===== 3. 原子操作 =====
Console.WriteLine("\n== 3. 原子操作 ==");
var stock = new ConcurrentDictionary<string, int>();
Console.WriteLine($"TryAdd(\"蘋果\", 10)：{stock.TryAdd("蘋果", 10)}");
Console.WriteLine($"再 TryAdd(\"蘋果\", 99)：{stock.TryAdd("蘋果", 99)}（已存在，不會覆蓋）");
Console.WriteLine($"TryUpdate(\"蘋果\", 7, 比較值 10)：{stock.TryUpdate("蘋果", 7, 10)}（目前是 10 才改成 7）");
Console.WriteLine($"TryUpdate(\"蘋果\", 5, 比較值 10)：{stock.TryUpdate("蘋果", 5, 10)}（目前已經不是 10）");
Console.WriteLine($"GetOrAdd(\"香蕉\", 3)：{stock.GetOrAdd("香蕉", 3)}");
Console.WriteLine($"AddOrUpdate(\"香蕉\", 1, 加 2)：{stock.AddOrUpdate("香蕉", 1, (_, old) => old + 2)}");
Console.WriteLine($"TryRemove(\"蘋果\")：{stock.TryRemove("蘋果", out int removed)}，拿到 {removed}");

// ===== 4. 先檢查再動作的競態，以及 GetOrAdd 與 Lazy<T> =====
Console.WriteLine("\n== 4. 8 條執行緒同時要同一個 key 的「昂貴物件」 ==");
int created = 0;
string CreateExpensive()
{
    Interlocked.Increment(ref created);
    Thread.Sleep(100);                                // 模擬很花時間的建立工作
    return $"物件#{Guid.NewGuid().ToString()[..4]}";
}

var checkThenAct = new ConcurrentDictionary<string, string>();
var seen1 = new ConcurrentBag<string>();
RunOnThreads(Threads, t =>
{
    if (!checkThenAct.ContainsKey("config"))          // 先檢查……
        checkThenAct["config"] = CreateExpensive();   // ……再動作：兩步之間別人也通過了檢查
    seen1.Add(checkThenAct["config"]);
});
Console.WriteLine($"ContainsKey 再指定：建立 {created} 次，各執行緒拿到 {seen1.Distinct().Count()} 種不同的物件");

created = 0;
var getOrAdd = new ConcurrentDictionary<string, string>();
var seen2 = new ConcurrentBag<string>();
RunOnThreads(Threads, t => seen2.Add(getOrAdd.GetOrAdd("config", _ => CreateExpensive())));
Console.WriteLine($"GetOrAdd(factory)：  建立 {created} 次，各執行緒拿到 {seen2.Distinct().Count()} 種不同的物件");

created = 0;
var lazy = new ConcurrentDictionary<string, Lazy<string>>();
var seen3 = new ConcurrentBag<string>();
RunOnThreads(Threads, t => seen3.Add(lazy.GetOrAdd("config", _ => new Lazy<string>(CreateExpensive)).Value));
Console.WriteLine($"GetOrAdd + Lazy<T>：  建立 {created} 次，各執行緒拿到 {seen3.Distinct().Count()} 種不同的物件");

// ===== 5. 列舉：Dictionary 會丟例外，ConcurrentDictionary 不會但不是快照 =====
Console.WriteLine("\n== 5. 一邊列舉一邊新增 ==");
var d = new Dictionary<int, string> { [1] = "a", [2] = "b", [3] = "c" };
try
{
    foreach (var pair in d)
        d[pair.Key + 100] = "new";
}
catch (InvalidOperationException e)
{
    Console.WriteLine($"Dictionary：{e.GetType().Name}：{e.Message}");
}

var cd = new ConcurrentDictionary<int, string> { [1] = "a", [2] = "b", [3] = "c" };
int visited = 0;
foreach (var pair in cd)
{
    visited++;
    if (pair.Key < 100) cd[pair.Key + 100] = "new";
}
Console.WriteLine($"ConcurrentDictionary：沒有例外；列舉開始時 3 筆，列舉中看到 {visited} 筆，結束後共 {cd.Count} 筆（不是快照）");
var snapshot = cd.ToArray();                          // 需要固定的快照就用 ToArray（會鎖住全部分段）
Console.WriteLine($"ToArray 快照：{snapshot.Length} 筆");

// ===== 6. Count 很貴：會鎖住所有分段 =====
Console.WriteLine("\n== 6. 呼叫 Count 10 萬次 ==");
var big = new ConcurrentDictionary<int, int>();
for (int i = 0; i < 1_000; i++) big[i] = i;
var small = new Dictionary<int, int>(big);
sw.Restart();
long c1 = 0;
for (int i = 0; i < 100_000; i++) c1 += small.Count;
long dictMs = sw.ElapsedMilliseconds;
sw.Restart();
long c2 = 0;
for (int i = 0; i < 100_000; i++) c2 += big.Count;
Console.WriteLine($"Dictionary.Count：{dictMs} ms；ConcurrentDictionary.Count：{sw.ElapsedMilliseconds} ms");

// ===== 7. 建好後只讀：FrozenDictionary =====
Console.WriteLine("\n== 7. 建好後只讀：FrozenDictionary ==");
FrozenDictionary<string, string> countries = new Dictionary<string, string>
{
    ["TW"] = "台灣",
    ["JP"] = "日本",
    ["US"] = "美國"
}.ToFrozenDictionary();                              // 建立時多花一點時間，換取之後更快的讀取
var lookups = new ConcurrentBag<string>();
RunOnThreads(Threads, t => lookups.Add(countries[t % 2 == 0 ? "TW" : "JP"]));
Console.WriteLine($"8 條執行緒同時讀取：{string.Join("、", lookups.Distinct().Order())}，不需要任何鎖");

// ===== 8. 跨多個 key 的一致性：要自己 lock =====
Console.WriteLine("\n== 8. 兩個帳戶互相轉帳，總額應該永遠是 1000 ==");
var accounts = new ConcurrentDictionary<string, int> { ["A"] = 500, ["B"] = 500 };
int badReads = CountInconsistentTotals(accounts, useLock: false);
Console.WriteLine($"ConcurrentDictionary（每個操作原子，但沒有跨 key 鎖）：讀到總額不是 1000 的次數 {badReads}");
accounts = new ConcurrentDictionary<string, int> { ["A"] = 500, ["B"] = 500 };
badReads = CountInconsistentTotals(accounts, useLock: true);
Console.WriteLine($"轉帳與讀取都包在同一個 lock 裡：讀到總額不是 1000 的次數 {badReads}");

// ---- 工具 ----
void RunOnThreads(int count, Action<int> work)
{
    using var start = new ManualResetEventSlim(false);
    var threads = Enumerable.Range(0, count)
        .Select(t => new Thread(() => { start.Wait(); work(t); }) { IsBackground = true })
        .ToList();
    threads.ForEach(th => th.Start());
    start.Set();                                      // 所有執行緒同時起跑，讓競態更容易出現
    threads.ForEach(th => th.Join());
}

int CountInconsistentTotals(ConcurrentDictionary<string, int> acc, bool useLock)
{
    var transferLock = new Lock();
    int bad = 0;
    bool done = false;
    var reader = new Thread(() =>
    {
        while (!Volatile.Read(ref done))
        {
            int total;
            if (useLock)
                lock (transferLock) { total = acc["A"] + acc["B"]; }
            else
                total = acc["A"] + acc["B"];
            if (total != 1000) Interlocked.Increment(ref bad);
        }
    });
    reader.Start();
    RunOnThreads(4, t =>
    {
        for (int i = 0; i < 200_000; i++)
        {
            string from = (i + t) % 2 == 0 ? "A" : "B";
            string to = from == "A" ? "B" : "A";
            if (useLock)
            {
                lock (transferLock)
                {
                    acc[from] -= 1;
                    acc[to] += 1;
                }
            }
            else
            {
                acc.AddOrUpdate(from, 0, (_, v) => v - 1);   // 單一操作是原子的……
                acc.AddOrUpdate(to, 0, (_, v) => v + 1);     // ……但兩步之間別人看得到「錢不見了」
            }
        }
    });
    Volatile.Write(ref done, true);
    reader.Join();
    return bad;
}
```

某次執行的結果（時間和數字每次都會不同，多執行緒的錯誤本來就不是每次都一樣）：

- **第 1 段**：單執行緒新增並讀取 100 萬筆，`ConcurrentDictionary` 明顯比較慢。這一段用 `Stopwatch` 在 Debug 組態下計時，只能看出大概的方向；正式的比較見上方「用 BenchmarkDotNet 量測的結果」。
- **第 2 段**：沒加鎖的 `Dictionary` 丟出 `IndexOutOfRangeException` 或 `InvalidOperationException`。`Dictionary + lock` 和 `AddOrUpdate` 都得到正確的 800000。用 `ConcurrentDictionary` 但「讀了再寫」只得到約 65 萬，大約 15% 的加法不見了。
- **第 4 段**：`ContainsKey` 再指定，建立了 8 次，各執行緒拿到 6～8 種不同的物件。`GetOrAdd(factory)` 也建立了 8 次，但大家拿到同一個物件。改存 `Lazy<T>` 後只建立 1 次。
- **第 5 段**：`Dictionary` 一邊列舉一邊新增丟出 `InvalidOperationException`；`ConcurrentDictionary` 沒有例外，列舉中看到了列舉開始後才加入的資料。
- **第 6 段**：呼叫 `Count` 10 萬次，`ConcurrentDictionary` 比 `Dictionary` 慢上好幾個數量級。這一段同樣只是 `Stopwatch` 的粗略示意，每次呼叫的成本見 BenchmarkDotNet 報告。
- **第 8 段**：沒有跨 key 的鎖時，讀取執行緒看到「總額不是 1000」數百萬次；轉帳和讀取都放進同一把鎖後是 0 次。

### 常見錯誤

- **以為「我只是讀」就安全**：只讀安全的前提是「同一時間沒有任何人在寫」。只要有一條背景執行緒偶爾更新快取，所有讀取的執行緒都可能出錯。
- **鎖只包了寫入**：用 `lock` 保護 `Dictionary` 時，讀取也要放進同一把鎖，否則讀取仍可能看到寫到一半的內部結構。
- **以為換成 ConcurrentDictionary 就全部安全**：`ContainsKey` 再指定、`dict[key]++`、讀了再寫，都是兩個各自安全的操作拼在一起，合起來仍然有競態。
- **在 GetOrAdd 的 factory 裡做有副作用的事**：factory 可能執行好幾次，寄信、扣款、寫資料庫都可能重複發生。改存 `Lazy<T>`，或把副作用移到 factory 外面。
- **在迴圈裡反覆呼叫 Count 或 Keys**：每次都會鎖住所有分段。需要判斷是否為空時考慮 `IsEmpty`，需要多次使用 key 清單時先 `ToArray()` 存成快照。
- **把列舉結果當成快照**：`foreach` 走訪 `ConcurrentDictionary` 時看到的資料，可能混著列舉前和列舉中的狀態，不適合拿來計算必須一致的總和。
- **拿 ConcurrentDictionary 當工作佇列**：要讓一邊放工作、另一邊取出處理，用的是生產者／消費者佇列（`Channel<T>`、`BlockingCollection<T>` 等），見[第 39 章](../39-producer-consumer-queues/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：Dictionary&lt;TKey,TValue&gt; 類別（含執行緒安全說明）](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.generic.dictionary-2)
- [Microsoft Learn：ConcurrentDictionary&lt;TKey,TValue&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.concurrent.concurrentdictionary-2)
- [Microsoft Learn：執行緒安全集合](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/thread-safe/)
- [Microsoft Learn：使用執行緒安全集合的時機](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/thread-safe/when-to-use-a-thread-safe-collection)
- [Microsoft Learn：如何在 ConcurrentDictionary 中新增和移除項目](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/thread-safe/how-to-add-and-remove-items)
- [Microsoft Learn：Lazy&lt;T&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.lazy-1)
- [Microsoft Learn：FrozenDictionary&lt;TKey,TValue&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.frozen.frozendictionary-2)
- [第 40 章：.NET 的鎖：lock、Lock 與 SemaphoreSlim](../40-locking-in-dotnet/README.zh-TW.md)

以上連結皆於 2026-12-20 實際開啟確認。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/38-dictionary-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/38-dictionary-vs-concurrent-dictionary
dotnet run
```

整段大約需要 5～10 秒。多執行緒的結果每次執行都可能不同，這正是這一章要說明的現象。

---

[← 上一章](../37-performance-and-memory/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../39-producer-consumer-queues/README.zh-TW.md)
