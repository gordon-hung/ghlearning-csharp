# 第 22 章：非同步進階（取消、`ValueTask`、非同步串流與死結）

[English](README.md) ｜ 繁體中文

會用 `async`／`await` 之後，真正讓後端程式出問題的多半是細節：逾時和使用者取消分不清楚、好幾個工作裡有一個失敗、一次對資料庫送出太多查詢，或是一行 `.Result` 讓整個程式卡死。這一章接著[第 21 章](../21-async-await/README.zh-TW.md)，把這些情況用可以執行的範例重現出來，再說明怎麼處理。

### 重點摘要

- 用 `CreateLinkedTokenSource` 合併逾時與使用者的取消，並用例外篩選分辨是哪一種
- `WaitAsync` 只是「不等了」，原本的工作還在跑
- `Task.WhenAll` 有工作失敗時，其他工作的結果還在，可以逐一檢查；`Task.WhenEach` 讓先完成的先處理
- 用 `Parallel.ForEachAsync` 限制同時進行的數量
- `ValueTask<T>` 適合「結果常常已經在手上」的方法，而且只能 `await` 一次；預設還是用 `Task<T>`
- `IAsyncEnumerable<T>` 一筆一筆拿資料，提早離開時後面的就不會再查
- 不要用 `.Result`、`.Wait()` 等非同步工作：有 `SynchronizationContext` 時會死結，沒有時也會佔住執行緒
- `ConfigureAwait(false)` 寫在函式庫裡；應用程式的程式碼通常不需要

### 觀念講解

**比喻：** 把 `SynchronizationContext` 想成只有一位店員的櫃台。店員送出一張訂單給廚房（開始非同步工作），正確的做法是先去招呼別的客人，餐好了再回來處理（`await`）。如果店員站在出餐口一直等（`.Wait()`），而廚房規定「餐點要由店員本人回櫃台簽收才算完成」，店員在等餐、餐在等店員，兩邊就永遠卡住，這就是死結。

#### 取消：分清楚逾時和使用者喊停

後端常同時有兩個取消的理由：使用者關掉網頁，以及查詢太久。`CancellationTokenSource.CreateLinkedTokenSource` 把兩個 token 合成一個，任何一邊取消，工作都會停。

兩種情況丟出的都是 `OperationCanceledException`，處理方式卻不同：逾時要回報錯誤或重試，使用者取消則不用再做什麼。範例用 `catch ... when` 檢查是哪個來源觸發，把逾時轉成 `TimeoutException`，使用者取消就讓它照原樣往外丟。

不支援 `CancellationToken` 的舊 API 可以用 `WaitAsync(逾時)`，但它只是「不等了」。範例印出原本的工作還沒停，後來也真的做完了，它佔用的連線或記憶體在那之前都不會釋放。所以只要 API 收 token，就優先傳 token。

#### `Task.WhenAll`：一個失敗，其他的還在

`WhenAll` 會等**全部**結束才回報，不會因為一個失敗就提早停下，也不會取消其他工作。`await` 只丟出其中一個例外，但每個 `Task` 都還在手上，可以逐一檢查 `IsCompletedSuccessfully` 和 `Exception`。

範例用 `ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing)`（.NET 8 起）等全部結束，先不丟例外，再一個一個看結果。這個選項只能用在沒有回傳值的 `Task`，所以要先轉型。已經確定完成的 `Task` 讀 `.Result` 不會卡住，是少數可以用它的時機。

想要「誰先完成就先處理誰」，用 `Task.WhenEach`（.NET 9 起）搭配 `await foreach`，不必自己用 `WhenAny` 寫迴圈。

#### 限制同時進行的數量

`Task.WhenAll(ids.Select(QueryAsync))` 有一萬個 id，就會同時送出一萬個查詢，很快會把資料庫連線用完。`Parallel.ForEachAsync` 用 `MaxDegreeOfParallelism` 設定上限，做完一個才補下一個。

兩邊速度不同、需要先排隊再處理時，改用[第 31 章](../../07-advanced-topics/31-producer-consumer-queues/README.zh-TW.md)的 `Channel<T>`；只想限制某一小段程式，用[第 32 章](../../07-advanced-topics/32-locking-in-dotnet/README.zh-TW.md)的 `SemaphoreSlim`。

#### `ValueTask<T>`：結果常常已經在手上

`async` 方法回傳 `Task<T>` 時，通常要在受控堆積上建立一個物件。如果方法大多數時候都能馬上回答（例如快取命中），可以改回傳 `ValueTask<T>`，直接把結果包在 struct 裡，不必建立 `Task`。

代價是使用上的限制。同一個 `ValueTask<T>`：

- 只能 `await` 一次，不能存起來重複等。
- 不能同時被兩個地方等。
- 還沒完成時，不能讀 `.Result`。

需要這些用法時，先呼叫一次 `AsTask()` 轉成 `Task<T>`。官方建議**預設用 `Task<T>`**，量測後確定配置是問題，再換成 `ValueTask<T>`。

#### `IAsyncEnumerable<T>`：一筆一筆拿

回傳 `Task<List<T>>` 要等全部資料到齊才能開始處理，也要全部放進記憶體。`IAsyncEnumerable<T>` 搭配 `yield return` 是拿到一筆就交出一筆。

範例的訂單分成三頁。讀到第 3 筆就 `break`，第 3 頁從頭到尾沒有查過，而且 `finally` 照樣執行，連線有關掉。

取消時，呼叫的人用 `.WithCancellation(token)` 傳入 token，方法的參數要加上 `[EnumeratorCancellation]` 才收得到。範例在處理訂單 1 時就喊停，卻還是印出訂單 2，因為第 1 頁的兩筆已經拿到了，要到查第 2 頁的 `Task.Delay` 才會檢查 token。取消只是請求，程式檢查到的時候才會停。

#### 死結與 `ConfigureAwait`

`await` 預設會記住目前的 `SynchronizationContext`，完成後回到同一個環境繼續。WinForms 和 WPF 的 UI 執行緒有這個環境，讓 `await` 之後可以直接更新畫面；主控台程式和 ASP.NET Core 沒有。

範例用 `SingleThreadContext` 模擬只有一條執行緒的環境，試了三種寫法：

| 寫法 | 結果 | 原因 |
| --- | --- | --- |
| `LoadAsync().Wait(500)` | 沒有完成 | 唯一的執行緒在等工作，工作在等這條執行緒 |
| `LoadWithoutContextAsync().Wait(5000)` | 完成 | `ConfigureAwait(false)` 讓後半段改在執行緒集區繼續 |
| `await LoadAsync()` | 完成 | 等的時候把執行緒讓出來 |

範例的 `Wait` 有設時間上限才能繼續執行；沒有上限的 `.Wait()` 或 `.Result` 會永遠卡住。

**該用哪一種？** 正確的解法是第三種：從頭到尾都用 `await`。第二種只要呼叫路徑上有任何一個 `await` 漏寫，死結就會回來，不能當成可以 `.Result` 的理由。

- **寫函式庫**：不知道會被誰呼叫，每個 `await` 都加上 `ConfigureAwait(false)`。
- **寫應用程式**：UI 程式需要回到 UI 執行緒，不要加；ASP.NET Core 沒有 `SynchronizationContext`，加不加都一樣，通常不寫。

**ASP.NET Core 不會這樣死結，也不能用 `.Result`**：每個在等的請求都佔住一條執行緒集區的執行緒，請求一多，執行緒不夠用，所有請求都跟著變慢。這叫執行緒集區飢餓（thread pool starvation）。

### 範例程式

```csharp
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

// ---- 1. 取消：分清楚是逾時，還是使用者喊停 ----
Console.WriteLine("== 1. 取消與逾時 ==");
Console.WriteLine(await QueryWithTimeoutAsync(50, TimeSpan.FromSeconds(5), CancellationToken.None));

try
{
    await QueryWithTimeoutAsync(5000, TimeSpan.FromMilliseconds(100), CancellationToken.None);
}
catch (TimeoutException ex)
{
    Console.WriteLine($"逾時：{ex.Message}");
}

using (CancellationTokenSource user = new CancellationTokenSource())
{
    Task<string> query = QueryWithTimeoutAsync(5000, TimeSpan.FromSeconds(5), user.Token);
    user.Cancel();                                      // 使用者按下「取消」
    try
    {
        await query;
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine($"使用者取消，Task 的狀態是 {query.Status}");
    }
}

Task<string> legacy = OldApiAsync();                    // 不支援 CancellationToken 的舊 API
try
{
    await legacy.WaitAsync(TimeSpan.FromMilliseconds(100));
}
catch (TimeoutException)
{
    Console.WriteLine($"WaitAsync 不等了，但工作停了嗎？{legacy.IsCompleted}");
}
Console.WriteLine($"後來它還是做完了：{await legacy}");

// ---- 2. WhenAll：一個失敗，其他的結果還在 ----
Console.WriteLine("== 2. Task.WhenAll 的例外 ==");
Task<int>[] stock = [GetStockAsync("紅茶", 150), GetStockAsync("缺貨茶", 50), GetStockAsync("綠茶", 100)];
await ((Task)Task.WhenAll(stock)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing); // 等全部結束，先不丟例外
foreach (Task<int> task in stock)
{
    Console.WriteLine(task.IsCompletedSuccessfully ? $"成功：{task.Result} 杯" : $"失敗：{task.Exception!.InnerException!.Message}");
}

// WhenEach：誰先完成就先處理誰
await foreach (Task<string> done in Task.WhenEach(DelayAsync("慢", 300), DelayAsync("快", 50), DelayAsync("中", 150)))
{
    Console.Write($"{await done} ");
}
Console.WriteLine();

// ---- 3. 限制同時進行的數量 ----
Console.WriteLine("== 3. 限制同時數量 ==");
Lock gate = new Lock();
int running = 0;
int peak = 0;
await Parallel.ForEachAsync(Enumerable.Range(1, 12), new ParallelOptions { MaxDegreeOfParallelism = 3 }, async (id, token) =>
{
    lock (gate)
    {
        running++;
        peak = Math.Max(peak, running);
    }
    await Task.Delay(50, token);
    lock (gate)
    {
        running--;
    }
});
Console.WriteLine($"12 件工作都做完了，同時進行沒有超過 3 件？{peak <= 3}");

// ---- 4. ValueTask：結果常常已經在手上 ----
Console.WriteLine("== 4. ValueTask ==");
PriceCache cache = new PriceCache();
ValueTask<decimal> first = cache.GetAsync("紅茶");
Console.WriteLine($"第一次：馬上有結果嗎？{first.IsCompleted}，價格 {await first}");
ValueTask<decimal> second = cache.GetAsync("紅茶");
Console.WriteLine($"第二次：馬上有結果嗎？{second.IsCompleted}，價格 {await second}，資料庫共查了 {cache.DatabaseQueries} 次");

// ---- 5. IAsyncEnumerable：一頁一頁拿 ----
Console.WriteLine("== 5. 非同步串流 ==");
await foreach (int orderId in ReadOrdersAsync())
{
    Console.WriteLine($"  處理訂單 {orderId}");
    if (orderId == 3)
    {
        break;                                          // 提早離開，後面的頁不會再查
    }
}

using (CancellationTokenSource stop = new CancellationTokenSource())
{
    try
    {
        await foreach (int orderId in ReadOrdersAsync().WithCancellation(stop.Token))
        {
            Console.WriteLine($"  處理訂單 {orderId}，然後喊停");
            stop.Cancel();
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("  串流已取消");
    }
}

// ---- 6. 死結：在只有一條執行緒的環境裡同步等待 ----
Console.WriteLine("== 6. 同步等待造成的死結 ==");
Console.WriteLine($"主控台程式有 SynchronizationContext 嗎？{SynchronizationContext.Current is not null}");
using (SingleThreadContext ui = new SingleThreadContext())  // 模擬 WinForms／WPF 的 UI 執行緒
{
    bool blocked = await ui.RunAsync(() => Task.FromResult(LoadAsync().Wait(500)));
    Console.WriteLine($"UI 執行緒用 Wait() 等：500 毫秒內完成？{blocked}");

    bool configured = await ui.RunAsync(() => Task.FromResult(LoadWithoutContextAsync().Wait(5000)));
    Console.WriteLine($"方法裡用了 ConfigureAwait(false)：完成？{configured}");

    bool awaited = await ui.RunAsync(async () =>
    {
        int before = Environment.CurrentManagedThreadId;
        await LoadAsync();
        return before == Environment.CurrentManagedThreadId;
    });
    Console.WriteLine($"改用 await：完成，而且回到同一條 UI 執行緒？{awaited}");
}

// ==== 1. 取消 ====
static async Task<string> QueryWithTimeoutAsync(int workMilliseconds, TimeSpan timeout, CancellationToken userToken)
{
    using CancellationTokenSource timeoutSource = new CancellationTokenSource(timeout);
    using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(userToken, timeoutSource.Token);
    try
    {
        await Task.Delay(workMilliseconds, linked.Token); // 任何一邊取消，這裡都會停
        return "查詢完成";
    }
    catch (OperationCanceledException) when (timeoutSource.IsCancellationRequested && !userToken.IsCancellationRequested)
    {
        throw new TimeoutException($"超過 {timeout.TotalMilliseconds} 毫秒");
    }
}

static async Task<string> OldApiAsync()
{
    await Task.Delay(300);
    return "舊 API 的結果";
}

// ==== 2. WhenAll 與 WhenEach ====
static async Task<int> GetStockAsync(string name, int milliseconds)
{
    await Task.Delay(milliseconds);
    return name == "缺貨茶" ? throw new InvalidOperationException($"查不到{name}") : milliseconds;
}

static async Task<string> DelayAsync(string name, int milliseconds)
{
    await Task.Delay(milliseconds);
    return name;
}

// ==== 5. 非同步串流 ====
static async IAsyncEnumerable<int> ReadOrdersAsync([EnumeratorCancellation] CancellationToken token = default)
{
    try
    {
        for (int page = 1; page <= 3; page++)
        {
            Console.WriteLine($"  查詢第 {page} 頁");
            await Task.Delay(50, token);
            yield return page * 2 - 1;                  // 每頁兩筆
            yield return page * 2;
        }
    }
    finally
    {
        Console.WriteLine("  關閉連線");                // 提早離開或取消也會執行
    }
}

// ==== 6. 死結 ====
static async Task<string> LoadAsync()
{
    await Task.Delay(50);                               // 之後要回到原本的執行緒才能繼續
    return "資料";
}

static async Task<string> LoadWithoutContextAsync()
{
    await Task.Delay(50).ConfigureAwait(false);         // 之後在哪條執行緒繼續都可以
    return "資料";
}

// ==== 4. ValueTask ====
class PriceCache
{
    private readonly Dictionary<string, decimal> _prices = [];

    public int DatabaseQueries { get; private set; }

    public ValueTask<decimal> GetAsync(string name) =>
        _prices.TryGetValue(name, out decimal price)
            ? ValueTask.FromResult(price)               // 已經有答案，不用建立 Task
            : new ValueTask<decimal>(QueryDatabaseAsync(name));

    private async Task<decimal> QueryDatabaseAsync(string name)
    {
        DatabaseQueries++;
        await Task.Delay(50);
        return _prices[name] = 35m;
    }
}

// ==== 只有一條執行緒的環境，像 UI 程式：所有工作排隊，由同一條執行緒依序執行 ====
class SingleThreadContext : SynchronizationContext, IDisposable
{
    private readonly BlockingCollection<Action> _queue = [];

    public SingleThreadContext()
    {
        Thread thread = new Thread(() =>
        {
            SetSynchronizationContext(this);
            foreach (Action action in _queue.GetConsumingEnumerable())
            {
                action();
            }
        });
        thread.IsBackground = true;
        thread.Start();
    }

    public override void Post(SendOrPostCallback callback, object? state) => _queue.Add(() => callback(state));

    public Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        TaskCompletionSource<T> result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _queue.Add(async () =>
        {
            try
            {
                result.SetResult(await work());
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });
        return result.Task;
    }

    public void Dispose() => _queue.CompleteAdding();
}
```

執行結果：

```
== 1. 取消與逾時 ==
查詢完成
逾時：超過 100 毫秒
使用者取消，Task 的狀態是 Canceled
WaitAsync 不等了，但工作停了嗎？False
後來它還是做完了：舊 API 的結果
== 2. Task.WhenAll 的例外 ==
成功：150 杯
失敗：查不到缺貨茶
成功：100 杯
快 中 慢 
== 3. 限制同時數量 ==
12 件工作都做完了，同時進行沒有超過 3 件？True
== 4. ValueTask ==
第一次：馬上有結果嗎？False，價格 35
第二次：馬上有結果嗎？True，價格 35，資料庫共查了 1 次
== 5. 非同步串流 ==
  查詢第 1 頁
  處理訂單 1
  處理訂單 2
  查詢第 2 頁
  處理訂單 3
  關閉連線
  查詢第 1 頁
  處理訂單 1，然後喊停
  處理訂單 2，然後喊停
  查詢第 2 頁
  關閉連線
  串流已取消
== 6. 同步等待造成的死結 ==
主控台程式有 SynchronizationContext 嗎？False
UI 執行緒用 Wait() 等：500 毫秒內完成？False
方法裡用了 ConfigureAwait(false)：完成？True
改用 await：完成，而且回到同一條 UI 執行緒？True
```

時間都留了餘裕，在一般電腦上結果應該相同；機器非常忙的時候，和時間有關的幾行可能不同。

### C# 版本小知識

- **例外篩選 `when`（C# 6.0）**：`catch (...) when (條件)`，條件不成立就當作沒接到，用來分辨取消的原因。見[第 17 章](../../03-whats-new/17-csharp-versions-1-to-6/README.zh-TW.md)。
- **一般化的非同步傳回型別（C# 7.0）**：`async` 方法從這一版開始可以回傳 `Task` 以外的型別，`ValueTask<T>` 才能用在 `async` 方法上。
- **非同步串流（C# 8）**：`IAsyncEnumerable<T>`、`await foreach` 與 `async` 方法裡的 `yield return`。同一版還有 `await using`，用來釋放實作 `IAsyncDisposable` 的物件。

C# 7.0 與 C# 8 的功能見[第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)。`WaitAsync` 和 `Parallel.ForEachAsync`（.NET 6）、`ConfigureAwaitOptions`（.NET 8）、`Task.WhenEach`（.NET 9）是 .NET 的 API，和 C# 版本無關。

### 常見錯誤

- **在非同步程式裡混用 `.Result` 或 `.Wait()`**：測試時沒事，換到 UI 程式就死結，到了伺服器則在流量大時變慢。非同步要一路 `await` 到最外層。
- **用 `Task.Run(...).Result` 繞過死結**：不會死結，但變成佔住兩條執行緒，執行緒集區飢餓更嚴重。
- **把逾時當成使用者取消**：`catch (OperationCanceledException)` 直接忽略，逾時就被默默吃掉，沒有人知道查詢一直失敗。
- **`CancellationTokenSource` 沒有 `Dispose`**：設了時間的來源裡有計時器，連結的來源會登記在原本的 token 上，要用 `using`。
- **以為 `WaitAsync` 會停下工作**：它只停止等待。反覆逾時重試，背後可能累積很多還在跑的工作。
- **以為 `WhenAll` 失敗就全部停止**：其他工作會繼續跑完。要一起停，就讓它們共用一個 `CancellationTokenSource`，有人失敗時呼叫 `Cancel()`。
- **`ValueTask` 存起來等兩次**：有時剛好能動，換了實作就出現錯誤的結果或例外。分析器規則 CA2012 可以抓到一部分。
- **`IAsyncEnumerable<T>` 方法的 token 沒加 `[EnumeratorCancellation]`**：`WithCancellation` 傳的 token 收不到，編譯器會給警告 CS8425。
- **在 ASP.NET Core 裡用 `Task.Run` 包資料庫查詢**：請求本來就在執行緒集區上執行，只是多換一次執行緒。`Task.Run` 留給需要大量計算、又不能卡住 UI 的時候。
- **射後不理（呼叫了卻不等）**：例外沒有人看到，程式關閉時工作也會被中斷。需要背景處理時，把工作放進[第 31 章](../../07-advanced-topics/31-producer-consumer-queues/README.zh-TW.md)的佇列，由專門的消費者執行（用 `BackgroundService` 寫，見[第 34 章](../../07-advanced-topics/34-generic-host/README.zh-TW.md)）。

### 資料來源與延伸閱讀

- [Microsoft Learn：非同步程式設計案例](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/async-scenarios)
- [Microsoft Learn：常見的非同步／等待錯誤](https://learn.microsoft.com/zh-tw/dotnet/standard/asynchronous-programming-patterns/common-async-bugs)
- [Microsoft Learn：接聽多個取消要求](https://learn.microsoft.com/zh-tw/dotnet/standard/threading/how-to-listen-for-multiple-cancellation-requests)（連結多個 token）
- [Microsoft Learn：Task.WaitAsync 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.task.waitasync)、[Task.WhenEach 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.task.wheneach)、[Parallel.ForEachAsync 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.parallel.foreachasync)
- [Microsoft Learn：ValueTask&lt;TResult&gt; 結構](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.valuetask-1)（使用限制與「預設用 `Task`」的建議）
- [Microsoft Learn：產生和使用非同步資料流](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/generate-consume-asynchronous-stream)
- [Microsoft Learn：偵錯執行緒集區飢餓](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/debug-threadpool-starvation)
- [Microsoft Learn：ASP.NET Core 最佳做法](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/best-practices)（避免同步等待與多餘的 `Task.Run`）
- Microsoft Learn 分析器規則：[CA2007](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca2007)（`ConfigureAwait`）、[CA2012](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca2012)（`ValueTask`）、[CA2016](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca2016)（往下傳 `CancellationToken`）
- [.NET 部落格：ConfigureAwait FAQ（Stephen Toub，英文）](https://devblogs.microsoft.com/dotnet/configureawait-faq/)
- [.NET 部落格：Understanding the Whys, Whats, and Whens of ValueTask（Stephen Toub，英文）](https://devblogs.microsoft.com/dotnet/understanding-the-whys-whats-and-whens-of-valuetask/)

以上連結皆於 2026-12-31 實際開啟確認。死結、提早離開串流、取消與逾時的行為，都用範例程式在 Windows 上實際執行確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。整段大約需要 2 秒。

```
cd 05-asynchronous-programming/22-advanced-async
dotnet run
```

---

[← 上一章](../21-async-await/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../06-csharp-concepts/23-methods/README.zh-TW.md)
