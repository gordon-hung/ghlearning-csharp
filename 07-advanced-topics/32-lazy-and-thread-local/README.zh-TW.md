# 第 32 章：`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`

[English](README.md) ｜ 繁體中文

有些物件建立起來很貴，最好等到第一次真的要用時才建立，這叫延遲初始化（lazy initialization）。一旦有多條執行緒同時要用，就得回答「要不要保證只建立一次」「建立失敗了怎麼辦」；如果每條執行緒需要的是自己的一份，那就是執行緒區域（thread-local）資料。這一章比較 .NET 提供的 `Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`，並對照 `[ThreadStatic]` 與 `AsyncLocal<T>`。

前置知識：[第 21 章 async/await](../../05-asynchronous-programming/21-async-await/README.zh-TW.md)、[第 31 章：.NET 的鎖](../31-locking-in-dotnet/README.zh-TW.md)。

### 重點摘要

- `Lazy<T>`：第一次讀 `Value` 才建立。`ExecutionAndPublication`（預設）保證 factory 只跑一次；`PublicationOnly` 讓多條執行緒同時跑 factory、採用第一個完成的結果；`None` 不上鎖。傳入 factory 且模式是 `ExecutionAndPublication` 或 `None` 時會快取例外，沒有 factory 的建構式和 `PublicationOnly` 不快取
- `LazyInitializer.EnsureInitialized`：直接初始化一個欄位，不多配置 `Lazy<T>` 包裝物件。只帶 target 的多載不上鎖，factory 可能跑好幾次、只採用第一個；要保證只跑一次，用帶 `ref bool` 和 `syncLock` 的多載。例外不快取
- `ThreadLocal<T>`：每條執行緒各一份，各跑一次 factory；用完要 `Dispose`；`trackAllValues: true` 才能讀 `Values`；執行緒集區重用執行緒時，上一個工作留下的值還在；`await` 之後可能換了執行緒，跨 `await` 要用 `AsyncLocal<T>`
- `[ThreadStatic]`：欄位宣告上的初始值只在一條執行緒上生效，其他執行緒看到的是預設值
- `Parallel.For`／`ForEach` 有內建的執行緒區域狀態多載；最後整理怎麼選

### 觀念講解

**比喻：** 延遲初始化像辦公室的咖啡機：不是一早就開機，而是第一個想喝的人才去開。`ExecutionAndPublication` 是門口貼一張「正在開機，請稍候」，其他人等第一個人開好再一起用；`PublicationOnly` 是大家同時各自去開一台，第一台開好的就成了公用的那台，其他人開好的直接收起來；`None` 是什麼規矩都沒有，只適合一個人的辦公室。`ThreadLocal<T>` 則是每個人桌上一台自己的咖啡機，`AsyncLocal<T>` 是隨身帶著走的保溫杯，換了座位（換了執行緒）也還在手上。

#### `Lazy<T>` 與三種執行緒安全模式

`Lazy<T>` 包著一個「怎麼建立」的 factory，第一次讀 `Value` 時才執行，之後一直回傳同一個值；`IsValueCreated` 可以查是不是已經建立了。沒有傳 factory 時，用 `T` 的無參數建構函式建立。

多條執行緒同時第一次讀 `Value` 時怎麼做，由 `LazyThreadSafetyMode` 決定：

| 模式 | 怎麼指定 | factory 跑幾次 | 適合 |
| --- | --- | --- | --- |
| `ExecutionAndPublication` | 預設；或 `isThreadSafe: true` | 只跑一次，其他執行緒等它跑完 | 大多數情況，尤其 factory 很貴或有副作用 |
| `PublicationOnly` | 只能用 `mode` 參數指定 | 每條同時進來的執行緒都可能各跑一次；採用第一個完成的結果，其他的丟掉 | factory 便宜又沒有副作用，不想讓執行緒互相等 |
| `None` | `isThreadSafe: false` | 不上鎖，只能在一條執行緒上用 | 確定只有一條執行緒，或自己另外做同步 |

範例讓 8 條執行緒同時讀 `Value`，factory 故意睡 100 ms：`ExecutionAndPublication` 只跑了 1 次；`PublicationOnly` 跑了 8 次，但 8 條執行緒拿到的仍是同一個物件。

#### `Lazy<T>` 的例外快取

factory 丟出例外時，`Lazy<T>` 會不會記住這個例外，要看怎麼建構它：

| 建構方式 | 例外會被快取嗎 |
| --- | --- |
| 傳入 factory，模式是 `ExecutionAndPublication`（含預設）或 `None` | 會：之後每次讀 `Value` 都丟出同一個例外，factory 不會再跑 |
| 傳入 factory，模式是 `PublicationOnly` | 不會：下次讀 `Value` 時重跑 factory |
| 沒有傳 factory（用無參數建構函式） | 不會 |

快取的意思是「一次失敗、永遠失敗」：例如第一次連線剛好網路不通，之後網路恢復了，這個 `Lazy<T>` 還是只會丟出當初的例外。需要失敗後能重試，就改用 `PublicationOnly`、`LazyInitializer`，或在失敗時換一個新的 `Lazy<T>`。範例裡沒有 factory 的建構式第一次丟出的是 `TargetInvocationException`，建構函式丟出的例外包在它的 `InnerException` 裡，因為 `Lazy<T>` 是透過 `Activator.CreateInstance` 呼叫建構函式的。

#### `LazyInitializer.EnsureInitialized`

`Lazy<T>` 本身是一個物件，值放在它裡面；有大量物件都要延遲初始化時，每個都多一個包裝物件，就多佔一份記憶體。`LazyInitializer` 是靜態類別，直接對一個欄位（用 `ref` 傳進去）做延遲初始化，欄位的型別就是值本身，不多配置包裝物件。

- **只帶 target 的多載**：`EnsureInitialized(ref target, factory)` 用「欄位是不是 `null`」判斷有沒有初始化過，所以只能用在參考型別。它不上鎖：多條執行緒同時進來時，factory 可能各跑一次，只有第一個存進欄位的結果被採用並回傳給所有人；其他結果直接丟掉，也不會幫你 `Dispose`。範例裡 factory 跑了 8 次，8 條執行緒拿到同一個物件。
- **帶 `ref bool` 和 `syncLock` 的多載**：`EnsureInitialized(ref target, ref initialized, ref syncLock, factory)` 用 `syncLock` 上鎖、用 `initialized` 記錄有沒有初始化過，保證 factory 只跑一次；`syncLock` 是 `null` 時它會自己建立一個鎖物件。因為不靠 `null` 判斷，值型別也能用。另外還有 `EnsureInitialized(ref target, ref syncLock, factory)`：會上鎖，但仍然用 `null` 判斷，只能用在參考型別。
- **例外不快取**：factory 丟出例外時欄位維持原狀，帶鎖的多載 `initialized` 也還是 `false`，下次呼叫會重跑 factory。
- **factory 回傳 `null`**：用 `null` 判斷的兩個多載（只帶 target、target 加 `syncLock`）會丟出 `InvalidOperationException`，因為存進 `null` 就等於沒有初始化；帶 `ref bool` 的多載則接受 `null`，把 `initialized` 設成 `true`，之後不會再呼叫 factory。

#### `ThreadLocal<T>`

- **每條執行緒各一份**：某條執行緒第一次讀 `Value` 時，為它跑一次 factory，之後這條執行緒讀到的都是自己那份。範例 4 條執行緒各讀 3 次，factory 跑了 4 次。`Value` 可以讀也可以寫；沒有給 factory 時，初始值是 `default(T)`。和 `Lazy<T>` 不同，它不會快取例外：這次讀 `Value` 時 factory 失敗，下次讀還會再試。
- **用完要 `Dispose`**：`ThreadLocal<T>` 實作 `IDisposable`。沒有呼叫 `Dispose` 的話，它佔用的資源要等垃圾回收器呼叫 finalizer 才會釋放。`Dispose` 之後再讀 `Value` 會丟出 `ObjectDisposedException`；`Dispose` 本身不是執行緒安全的，不要在別的執行緒還在用時呼叫。
- **`trackAllValues`**：預設是 `false`，這時讀 `Values` 會丟出 `InvalidOperationException`。建構時傳 `trackAllValues: true`，`Values` 才會列出每條存取過的執行緒最後存的值，連已經結束的執行緒也算在內。適合「每條執行緒各算一份，最後彙總」的情況。
- **執行緒集區重用執行緒時，舊值還在**：執行緒集區的執行緒做完一件工作，會回去等下一件。重用時並不會清除 thread-local storage 和 `[ThreadStatic]` 欄位，所以下一個工作可能讀到上一個工作留下的值。範例連續跑幾個 `Task.Run`，某個工作一開始就讀到前一個工作存的「請求 N」。在 `Task.Run`、`Parallel` 這類跑在執行緒集區上的程式碼裡，用 `ThreadLocal<T>` 存「這一次工作」的資料，用完要自己清掉。
- **`await` 之後可能換了執行緒**：`await` 之後的程式可能在另一條執行緒繼續，`ThreadLocal<T>` 讀到的就是那條執行緒的值。範例從一條專用執行緒開始，`await` 之後換到執行緒集區的執行緒，`ThreadLocal<T>` 讀到 `null`。跨 `await` 要用 `AsyncLocal<T>`。

#### `[ThreadStatic]`

在 `static` 欄位加上 `[ThreadStatic]`，每條執行緒就各有一份。陷阱在初始值：`[ThreadStatic] static int Counter = 1;` 的 `= 1` 只在執行靜態初始化的那條執行緒上生效，其他執行緒看到的是 `0`（參考型別則是 `null`）。官方文件建議不要替 `[ThreadStatic]` 欄位寫初始值。`ThreadLocal<int>(() => 1)` 則是每條執行緒第一次讀時都跑 factory，大家都是 `1`。

`[ThreadStatic]` 的好處是不需要包裝物件、不用 `Dispose`，讀取和 `Lazy<T>` 一樣快（見下方量測）；缺點是只能用在 `static` 欄位、沒有初始化用的 factory，也一樣有執行緒集區重用與 `await` 換執行緒的問題。

#### `AsyncLocal<T>`

`AsyncLocal<T>` 的值跟著非同步流程走：同一個 async 方法在 `await` 前後讀到同一個值，不管中間換了幾條執行緒。值會往下流到這個流程啟動的子工作（`Task.Run`、呼叫的 async 方法），但子工作改了值不會傳回呼叫端。範例裡子工作讀得到外層設定的 `"外層"`，改成別的值之後，外層讀到的仍是 `"外層"`。常見用途是 log 的關聯 ID、目前的使用者這類「跟著一次請求走」的環境資料。

#### Parallel.For／ForEach 的執行緒區域狀態

平行迴圈裡要累加小計時，不必自己用 `ThreadLocal<T>`：`Parallel.For` 和 `Parallel.ForEach` 有帶 `localInit`、`body`、`localFinally` 的多載。`localInit` 替每個工作建一份區域狀態，`body` 只改自己那份、不需要鎖，`localFinally` 在最後把各份合併一次，只有這一步需要 `Interlocked` 或鎖。範例加總 1 到 1,000,000，`localInit` 只跑了幾次，確切次數會隨機器與每次執行而變。

#### 用 BenchmarkDotNet 量測的結果

下面的數字出自 [`benchmarks/32-lazy-benchmarks`](../../benchmarks/32-lazy-benchmarks/README.zh-TW.md) 用 BenchmarkDotNet 在 Release 組態、.NET 11 上量測的報告：[初始化之後再讀一次](../../benchmarks/32-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md)、[建立並第一次取值](../../benchmarks/32-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md)。兩組都在單一執行緒上量測；量測用的機器與 .NET 版本記錄在報告開頭。

**初始化之後再讀一次**（括號裡是相對於 `Lazy<T>` 預設模式的倍數，都沒有配置記憶體）：

| `Lazy<T>` 預設 | `PublicationOnly` | `None` | `LazyInitializer` | `LazyInitializer` 帶鎖 | `ThreadLocal<T>` | `[ThreadStatic]` | `AsyncLocal<T>` |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0.97 ns | 0.96 ns（0.99） | 1.08 ns（1.12） | 1.12 ns（1.15） | 1.10 ns（1.13） | 1.58 ns（1.63） | 1.09 ns（1.13） | 1.89 ns（1.95） |

**建立並第一次取值**（值本身是一個 24 B 的 `object`）：

| | 時間 | 配置的記憶體 |
| --- | --- | --- |
| `Lazy<T>`，`ExecutionAndPublication`（基準） | 23.98 ns | 96 B |
| `Lazy<T>`，`PublicationOnly` | 13.29 ns（0.55 倍） | 64 B |
| `Lazy<T>`，`None` | 10.64 ns（0.44 倍） | 64 B |
| `LazyInitializer`，只帶 target | 11.62 ns（0.48 倍） | 24 B |
| `LazyInitializer`，帶 `ref bool` 和 `syncLock` | 28.27 ns（1.18 倍） | 48 B |
| 建立、讀取再 `Dispose` 一個 `ThreadLocal<T>` | 117.16 ns（4.89 倍） | 160 B |

- 初始化之後，每一種的讀取都只要 1～2 ns，差距可以忽略；`ThreadLocal<T>` 和 `AsyncLocal<T>` 稍慢，`[ThreadStatic]` 和 `Lazy<T>` 差不多。選擇時看的是語意，不是讀取速度。
- 差別在建立的時候：`LazyInitializer` 不帶鎖的多載只配置值本身的 24 B，`Lazy<T>` 預設模式另外多配置 72 B。只有一個 `Lazy<T>` 時這不算什麼；要延遲初始化的物件有成千上萬個時，這就是改用 `LazyInitializer` 的理由。
- `ThreadLocal<T>` 建立和 `Dispose` 都比較貴，適合建立一次、長期重複使用，不適合每次用到才臨時建一個。

#### 怎麼選

| 情況 | 選擇 |
| --- | --- |
| 大家共用一份、建立很貴的物件，第一次用到才建立 | `Lazy<T>`（預設的 `ExecutionAndPublication`） |
| 同上，但初始化失敗後要能重試 | factory 便宜又沒副作用時用 `PublicationOnly`；否則用帶 `ref bool` 和 `syncLock` 的 `LazyInitializer` |
| 很多欄位或陣列元素都要延遲初始化，不想每個多一個包裝物件 | `LazyInitializer.EnsureInitialized`；要保證 factory 只跑一次就用帶鎖的多載 |
| 每條執行緒一份、可以重複使用的物件（例如不是執行緒安全的暫存緩衝區） | `ThreadLocal<T>`，用完 `Dispose`；只需要一個 `static` 欄位、不想管 `Dispose`，可以用 `[ThreadStatic]`，但不要寫初始值 |
| 跟著一次請求或一個 async 流程走的資料，中間有 `await` | `AsyncLocal<T>` |
| 平行迴圈裡的小計 | `Parallel.For`／`ForEach` 帶 `localInit`／`localFinally` 的多載 |

### 範例程式

範例分成六段，用 8 條執行緒同時起跑，讓競態更容易出現。

```csharp
using System.Collections.Concurrent;

const int Threads = 8;

// ===== 1. Lazy<T>：三種執行緒安全模式 =====
Console.WriteLine("== 1. Lazy<T>：三種 LazyThreadSafetyMode ==");
foreach (var mode in new[] { LazyThreadSafetyMode.ExecutionAndPublication, LazyThreadSafetyMode.PublicationOnly })
{
    int runs = 0;
    var lazy = new Lazy<Connection>(() =>
    {
        int id = Interlocked.Increment(ref runs);
        Thread.Sleep(100);                            // 模擬很慢的初始化，讓多條執行緒同時擠進來
        return new Connection(id);
    }, mode);
    var seen = new ConcurrentBag<Connection>();
    RunOnThreads(Threads, _ => seen.Add(lazy.Value));
    Console.WriteLine($"{mode}：factory 跑了 {runs} 次，{Threads} 條執行緒拿到 {seen.Distinct().Count()} 個物件（#{lazy.Value.Id}）");
}

int noneRuns = 0;
var single = new Lazy<Connection>(() => new Connection(++noneRuns), LazyThreadSafetyMode.None);
Console.WriteLine($"None：建立後 IsValueCreated = {single.IsValueCreated}；讀兩次 Value 是同一個物件？{ReferenceEquals(single.Value, single.Value)}，factory 跑了 {noneRuns} 次（不上鎖，只能給單一執行緒用）");

Console.WriteLine("\n-- 例外快取：第 1 次初始化失敗，第 2 次再讀 Value --");
ShowLazyException("傳入 factory + ExecutionAndPublication", factory => new Lazy<Connection>(factory));
ShowLazyException("傳入 factory + None", factory => new Lazy<Connection>(factory, LazyThreadSafetyMode.None));
ShowLazyException("傳入 factory + PublicationOnly", factory => new Lazy<Connection>(factory, LazyThreadSafetyMode.PublicationOnly));

var noFactory = new Lazy<FlakyResource>();              // 沒有 factory：用無參數建構函式建立
Exception? ctorFirst = Catch(() => noFactory.Value);
Exception? ctorSecond = Catch(() => noFactory.Value);
Console.WriteLine($"沒有 factory 的建構式：第 1 次 {ctorFirst?.GetType().Name}，第 2 次{(ctorSecond is null ? "成功" : "又失敗")}，建構函式跑了 {FlakyResource.Attempts} 次 → 不快取");

// ===== 2. LazyInitializer.EnsureInitialized =====
Console.WriteLine("\n== 2. LazyInitializer.EnsureInitialized ==");
Connection? unlocked = null;                            // 欄位本身就是物件，沒有 Lazy<T> 包裝
int unlockedRuns = 0;
var unlockedSeen = new ConcurrentBag<Connection>();
RunOnThreads(Threads, _ => unlockedSeen.Add(LazyInitializer.EnsureInitialized(ref unlocked, () =>
{
    int id = Interlocked.Increment(ref unlockedRuns);
    Thread.Sleep(100);
    return new Connection(id);
})));
Console.WriteLine($"不帶鎖的多載：factory 跑了 {unlockedRuns} 次，{Threads} 條執行緒拿到 {unlockedSeen.Distinct().Count()} 個物件（只採用第一個存進欄位的 #{unlocked!.Id}）");

Connection? locked = null;
bool initialized = false;
object? syncLock = null;
int lockedRuns = 0;
var lockedSeen = new ConcurrentBag<Connection>();
RunOnThreads(Threads, _ => lockedSeen.Add(LazyInitializer.EnsureInitialized(ref locked, ref initialized, ref syncLock, () =>
{
    int id = Interlocked.Increment(ref lockedRuns);
    Thread.Sleep(100);
    return new Connection(id);
})!));
Console.WriteLine($"帶 ref bool 和 syncLock 的多載：factory 跑了 {lockedRuns} 次，{Threads} 條執行緒拿到 {lockedSeen.Distinct().Count()} 個物件");

Connection? retry = null;
int retryAttempts = 0;
Func<Connection> flaky = () => ++retryAttempts == 1 ? throw new InvalidOperationException("第一次連線失敗") : new Connection(retryAttempts);
Exception? retryFirst = Catch(() => LazyInitializer.EnsureInitialized(ref retry, flaky));
Exception? retrySecond = Catch(() => LazyInitializer.EnsureInitialized(ref retry, flaky));
Console.WriteLine($"例外（不帶鎖）：第 1 次 {retryFirst?.GetType().Name}，第 2 次{(retrySecond is null ? $"成功（#{retry!.Id}）" : "又失敗")} → 不快取，下次呼叫會重跑 factory");

Connection? lockedRetry = null;
bool lockedRetryInitialized = false;
object? lockedRetryLock = null;
retryAttempts = 0;
Exception? lockedFirst = Catch(() => LazyInitializer.EnsureInitialized(ref lockedRetry, ref lockedRetryInitialized, ref lockedRetryLock, flaky));
bool initializedAfterFailure = lockedRetryInitialized;
Exception? lockedSecond = Catch(() => LazyInitializer.EnsureInitialized(ref lockedRetry, ref lockedRetryInitialized, ref lockedRetryLock, flaky));
Console.WriteLine($"例外（帶鎖）：第 1 次 {lockedFirst?.GetType().Name}，失敗後 initialized = {initializedAfterFailure}，第 2 次{(lockedSecond is null ? $"成功（#{lockedRetry!.Id}）" : "又失敗")} → 一樣不快取");

string? text = null;
Exception? nullResult = Catch(() => LazyInitializer.EnsureInitialized(ref text, () => null!));
Console.WriteLine($"factory 回傳 null（只有 target 的多載）：{nullResult?.GetType().Name}");
object? textLock = null;
Exception? nullLocked = Catch(() => LazyInitializer.EnsureInitialized(ref text, ref textLock, () => null!));
Console.WriteLine($"factory 回傳 null（target + syncLock 的多載）：{nullLocked?.GetType().Name}");

string? maybeNull = null;
bool maybeInitialized = false;
object? maybeLock = null;
int nullRuns = 0;
for (int i = 0; i < 3; i++)
{
    LazyInitializer.EnsureInitialized(ref maybeNull, ref maybeInitialized, ref maybeLock, () => { nullRuns++; return null; });
}
Console.WriteLine($"factory 回傳 null（帶 ref bool 的多載）：不丟例外，呼叫 3 次 factory 只跑 {nullRuns} 次，initialized = {maybeInitialized}，值是 {maybeNull ?? "null"}");

// ===== 3. ThreadLocal<T> =====
Console.WriteLine("\n== 3. ThreadLocal<T> ==");
int perThreadRuns = 0;
using (var perThread = new ThreadLocal<Connection>(() => new Connection(Interlocked.Increment(ref perThreadRuns)), trackAllValues: true))
{
    RunOnThreads(4, _ =>
    {
        for (int i = 0; i < 3; i++) GC.KeepAlive(perThread.Value);   // 同一條執行緒讀 3 次，只有第一次會跑 factory
    });
    var ids = perThread.Values.Select(c => c.Id).Order();
    Console.WriteLine($"4 條執行緒各讀 3 次 Value：factory 跑了 {perThreadRuns} 次；trackAllValues: true，Values = [{string.Join(", ", ids)}]（執行緒結束了也還在）");
}

var untracked = new ThreadLocal<int>(() => 1);         // 預設 trackAllValues: false
Console.WriteLine($"trackAllValues: false 時讀 Values → {Catch(() => untracked.Values)?.GetType().Name}");
untracked.Dispose();
Console.WriteLine($"Dispose 之後讀 Value → {Catch(() => untracked.Value)?.GetType().Name}");

using var requestId = new ThreadLocal<string?>();
string? leftover = null;
for (int i = 1; i <= 50 && leftover is null; i++)
{
    int request = i;
    leftover = await Task.Run(() =>
    {
        string? previousLocal = requestId.Value;          // 新的工作照理說應該什麼都沒有
        string? previousStatic = RequestContext.Id;
        requestId.Value = $"請求 {request}";               // 用完沒有清掉
        RequestContext.Id = $"請求 {request}";
        return previousLocal is null ? null
            : $"第 {request} 個工作在執行緒 {Environment.CurrentManagedThreadId} 上，一開始就讀到 ThreadLocal = \"{previousLocal}\"、[ThreadStatic] = \"{previousStatic}\"";
    });
}
Console.WriteLine($"執行緒集區重用：{leftover ?? "這次沒有觀察到同一條執行緒被重用"}");

// ===== 4. [ThreadStatic]：初始值只在一條執行緒上生效 =====
Console.WriteLine("\n== 4. [ThreadStatic] 與 ThreadLocal<T> 的初始值 ==");
int staticHere = Counters.Counter;                      // 這條執行緒觸發了靜態初始化
int staticOther = -1;
var other = new Thread(() => staticOther = Counters.Counter);
other.Start();
other.Join();
Console.WriteLine($"[ThreadStatic] static int Counter = 1：執行初始化的執行緒讀到 {staticHere}，另一條執行緒讀到 {staticOther}");

using var betterCounter = new ThreadLocal<int>(() => 1);
int localHere = betterCounter.Value;
int localOther = -1;
var other2 = new Thread(() => localOther = betterCounter.Value);
other2.Start();
other2.Join();
Console.WriteLine($"ThreadLocal<int>(() => 1)：這條執行緒讀到 {localHere}，另一條執行緒讀到 {localOther}");

// ===== 5. 跨 await：AsyncLocal<T> =====
Console.WriteLine("\n== 5. 跨 await：ThreadLocal<T> 與 AsyncLocal<T> ==");
var asyncUser = new AsyncLocal<string?>();
using var threadUser = new ThreadLocal<string?>();
Task<string> flow = null!;
var starter = new Thread(() => flow = FlowAsync(asyncUser, threadUser));   // 從一條專用執行緒開始，await 之後一定換執行緒
starter.Start();
starter.Join();
Console.WriteLine(await flow);

asyncUser.Value = "外層";
string seenByChild = await Task.Run(() =>
{
    string? inherited = asyncUser.Value;               // 子工作看得到外層設定的值
    asyncUser.Value = "子工作改掉";                     // 但改了不會傳回外層
    return inherited ?? "null";
});
Console.WriteLine($"AsyncLocal 往下流、不往上流：子工作讀到 \"{seenByChild}\"，子工作改值後外層仍是 \"{asyncUser.Value}\"");

// ===== 6. Parallel.For／ForEach 的執行緒區域狀態 =====
Console.WriteLine("\n== 6. Parallel.For／ForEach 內建的執行緒區域狀態 ==");
long total = 0;
int forPartitions = 0;
Parallel.For(1, 1_000_001,
    () => { Interlocked.Increment(ref forPartitions); return 0L; },   // localInit：每個工作一份小計
    (i, _, subtotal) => subtotal + i,                                   // body：只改自己的小計，不必上鎖
    subtotal => Interlocked.Add(ref total, subtotal));                  // localFinally：最後合併一次
Console.WriteLine($"Parallel.For 加總 1 到 1,000,000 = {total}（預期 500000500000），localInit 跑了 {forPartitions} 次");

string[] words = ["apple", "banana", "cherry", "durian", "elderberry", "fig", "grape"];
int letters = 0;
Parallel.ForEach(words,
    () => 0,
    (word, _, count) => count + word.Length,
    count => Interlocked.Add(ref letters, count));
Console.WriteLine($"Parallel.ForEach 計算 {words.Length} 個單字的字母總數 = {letters}（預期 {words.Sum(w => w.Length)}）");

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

Exception? Catch(Func<object?> action)
{
    try { action(); return null; }
    catch (Exception e) { return e; }
}

void ShowLazyException(string label, Func<Func<Connection>, Lazy<Connection>> create)
{
    int attempts = 0;
    var lazy = create(() => ++attempts == 1 ? throw new InvalidOperationException("第一次連線失敗") : new Connection(attempts));
    Exception? first = Catch(() => lazy.Value);
    Exception? second = Catch(() => lazy.Value);
    string result = second is null
        ? $"第 2 次成功（#{lazy.Value.Id}）→ 不快取"
        : $"第 2 次丟出{(ReferenceEquals(first, second) ? "同一個" : "另一個")} {second.GetType().Name} → 快取";
    Console.WriteLine($"{label}：factory 跑了 {attempts} 次，{result}");
}

async Task<string> FlowAsync(AsyncLocal<string?> asyncLocal, ThreadLocal<string?> threadLocal)
{
    asyncLocal.Value = "小明";
    threadLocal.Value = "小明";
    int before = Environment.CurrentManagedThreadId;
    await Task.Delay(50);                             // 之後在執行緒集區的另一條執行緒繼續
    return $"await 前在執行緒 {before}、之後在執行緒 {Environment.CurrentManagedThreadId}：AsyncLocal = {asyncLocal.Value ?? "null"}，ThreadLocal = {threadLocal.Value ?? "null"}";
}

class Connection(int id)
{
    public int Id { get; } = id;
}

class FlakyResource
{
    public static int Attempts;

    public FlakyResource()
    {
        if (++Attempts == 1) throw new InvalidOperationException("第一次建立失敗");
    }
}

static class RequestContext
{
    [ThreadStatic] public static string? Id;
}

static class Counters
{
    [ThreadStatic] public static int Counter = 1;      // 只在執行靜態初始化的那條執行緒上是 1
}
```

某次執行的結果（執行緒編號、被採用的物件編號與 `localInit` 次數每次都可能不同）：

- **第 1 段**：`ExecutionAndPublication` 的 factory 跑 1 次，`PublicationOnly` 跑 8 次，兩者都只有 1 個物件被大家拿到；`None` 建立前 `IsValueCreated` 是 `False`。例外快取：傳入 factory 時 `ExecutionAndPublication` 和 `None` 第 2 次丟出同一個 `InvalidOperationException`，factory 只跑 1 次；`PublicationOnly` 第 2 次成功；沒有 factory 的建構式第 1 次丟出 `TargetInvocationException`，第 2 次成功。
- **第 2 段**：`LazyInitializer` 不帶鎖的多載 factory 跑 8 次、帶鎖的多載跑 1 次，都只有 1 個物件；兩種多載都不快取例外，帶鎖的多載失敗後 `initialized` 仍是 `False`；factory 回傳 `null` 時，只帶 target 和帶 `syncLock` 的多載丟出 `InvalidOperationException`，帶 `ref bool` 的多載不丟例外、factory 只跑 1 次。
- **第 3 段**：4 條執行緒的 factory 共跑 4 次，`Values` 列出 4 個值；`trackAllValues: false` 讀 `Values` 丟出 `InvalidOperationException`，`Dispose` 之後讀 `Value` 丟出 `ObjectDisposedException`；通常第 2 或第 3 個 `Task.Run` 就會一開始讀到前一個工作留下的「請求 N」（`ThreadLocal<T>` 和 `[ThreadStatic]` 都是）。
- **第 4 段**：`[ThreadStatic] static int Counter = 1` 在執行初始化的執行緒上是 `1`，另一條執行緒是 `0`；`ThreadLocal<int>(() => 1)` 兩邊都是 `1`。
- **第 5 段**：`await` 前後換了執行緒，`AsyncLocal<T>` 仍是「小明」，`ThreadLocal<T>` 變成 `null`；子工作讀得到「外層」，改值後外層仍是「外層」。
- **第 6 段**：`Parallel.For` 的總和是 500000500000，`localInit` 只跑了幾次到十幾次；`Parallel.ForEach` 的字母總數是 41。

### 常見錯誤

- **以為 `Lazy<T>` 失敗後會自己重試**：傳入 factory 的預設模式會快取例外，之後永遠丟出同一個例外。需要重試時見上方「怎麼選」。
- **`PublicationOnly` 配上很貴或有副作用的 factory**：同時進來的執行緒會各跑一次，例如各開一條資料庫連線，最後只留下一條。
- **用不帶鎖的 `LazyInitializer` 建立需要釋放的資源**：多建立出來、沒被採用的物件不會被 `Dispose`。改用帶 `ref bool` 和 `syncLock` 的多載。
- **用只帶 target 的多載初始化可能是 `null` 的值**：factory 回傳 `null` 會丟出 `InvalidOperationException`。值可能是 `null` 時用帶 `ref bool` 的多載。
- **替 `[ThreadStatic]` 欄位寫初始值**：只有一條執行緒看得到，其他執行緒是預設值。要每條執行緒都有初始值，改用 `ThreadLocal<T>` 的 factory。
- **忘了 `Dispose` `ThreadLocal<T>`**：資源要等 finalizer 才釋放。用 `using`，或在擁有它的類別的 `Dispose` 裡釋放（finalizer 與 Dispose 模式見[第 26 章](../26-garbage-collection/README.zh-TW.md)）。
- **沒開 `trackAllValues` 就讀 `Values`**：丟出 `InvalidOperationException`。
- **在執行緒集區上用 `ThreadLocal<T>` 或 `[ThreadStatic]` 存「這一次工作」的資料，用完沒清**：下一個工作會讀到上一個工作的值。
- **用 `ThreadLocal<T>` 或 `[ThreadStatic]` 跨 `await` 傳資料**：`await` 之後換了執行緒，值就不見了，甚至讀到別人的值。改用 `AsyncLocal<T>`，或乾脆用參數傳遞。
- **以為子工作改了 `AsyncLocal<T>` 會傳回呼叫端**：值只會往下流。需要把結果帶回來，就用回傳值。

### 資料來源與延伸閱讀

- [Microsoft Learn：延遲初始化](https://learn.microsoft.com/zh-tw/dotnet/framework/performance/lazy-initialization)（這一章的主要來源）
- [Microsoft Learn：如何：進行物件的延遲初始化](https://learn.microsoft.com/zh-tw/dotnet/framework/performance/how-to-perform-lazy-initialization-of-objects)
- [Microsoft Learn：`Lazy<T>` 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.lazy-1)
- [Microsoft Learn：LazyThreadSafetyMode 列舉](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.lazythreadsafetymode)
- [Microsoft Learn：LazyInitializer.EnsureInitialized 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.lazyinitializer.ensureinitialized)（各多載遇到 `null` 的行為、多建立的物件不會被釋放）
- [Microsoft Learn：`ThreadLocal<T>` 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.threadlocal-1)
- [Microsoft Learn：`ThreadLocal<T>`.Values 屬性](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.threadlocal-1.values)（`trackAllValues`）
- [Microsoft Learn：`ThreadLocal<T>`.Dispose 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.threadlocal-1.dispose)
- [Microsoft Learn：ThreadPool 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.threadpool)（重用執行緒時不會清除 thread-local storage 與 `[ThreadStatic]` 欄位）
- [Microsoft Learn：ThreadStaticAttribute 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threadstaticattribute)
- [Microsoft Learn：`AsyncLocal<T>` 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.asynclocal-1)
- [Microsoft Learn：如何：使用 Thread-Local 變數撰寫 Parallel.For 迴圈](https://learn.microsoft.com/zh-tw/dotnet/standard/parallel-programming/how-to-write-a-parallel-for-loop-with-thread-local-variables)
- [Microsoft Learn：如何：使用 partition-local 變數撰寫 Parallel.ForEach 迴圈](https://learn.microsoft.com/zh-tw/dotnet/standard/parallel-programming/how-to-write-a-parallel-foreach-loop-with-partition-local-variables)

以上連結皆於 2026-12-20 實際開啟確認。主要來源沒有涵蓋的行為（`ThreadLocal<T>` 的 `Dispose`、`trackAllValues`、執行緒集區重用、`LazyInitializer` 遇到 `null`）出自上列 API 文件，並用範例程式實際驗證過。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/32-lazy-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/32-lazy-and-thread-local
dotnet run
```

整段大約需要 1～2 秒。多執行緒的結果每次執行都可能不同。

---

[← 上一章](../31-locking-in-dotnet/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../08-roslyn-sdk/33-roslyn-sdk/README.zh-TW.md)
