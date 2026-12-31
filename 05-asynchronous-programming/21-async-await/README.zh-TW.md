# 第 21 章：非同步 async/await 基礎

[English](README.md) ｜ 繁體中文

非同步讓程式在「等」的時候可以去做別的事，是之後寫 Web API、讀檔案、連資料庫一定會用到的寫法。

### 重點摘要

- 「同步」和「非同步」的差別
- `async Task` 與 `async Task<T>` 方法，以及用 `await` 等待結果
- 用 `Task.WhenAll` 同時進行多件事，並用 `Stopwatch` 比較花費時間
- `Task.WhenAny`：誰先完成就用誰
- 用 `CancellationToken` 取消等太久的工作
- 非同步方法裡的例外：`await` 會丟回來，`try`／`catch` 照常使用

### 觀念講解

**比喻：做早餐。** 不懂非同步的人：站在爐子前等水開（什麼都不做），水開了才去烤吐司。懂非同步的人：按下煲水，接著就去放吐司，兩件事一起等。總時間只看最慢的那件。

- `async`：標記「這個方法裡面會有需要等的事」。
- `await`：「在這裡等結果，但等的時候不佔住程式」。
- `Task`：一張「取餐單」，代表一件進行中的工作；`Task<string>` 是會拿到一個字串的取餐單。
- `Task.Delay(3000)` 用來「模擬」要等 3 秒的工作，實務上換成下載網頁、查資料庫等真正要等的事。
- 非同步方法的名稱習慣以 `Async` 結尾。

關鍵差別：`await A(); await B();` 是「做完 A 再開始 B」。先把兩張取餐單拿在手上（`Task a = A(); Task b = B();`），再 `await Task.WhenAll(a, b)`，才是同時進行。

**WhenAny、取消與例外：**

- **`Task.WhenAny`**：`WhenAll` 是「全部完成才繼續」，`WhenAny` 是「任何一個完成就繼續」，回傳先完成的那個 `Task`。比喻：同時叫兩台計程車，先到的那台上車。注意另一個工作不會因此停下來，會繼續跑完。
- **取消**：呼叫的人建立 `CancellationTokenSource`（可以設定幾秒後自動取消），把它的 `Token` 傳進非同步方法；方法再把 token 傳給 `Task.Delay` 這類支援取消的 API。時間到了，等待中的 `Task.Delay` 會丟出 `OperationCanceledException`，呼叫的人接住它就知道「被取消了」。比喻：叫外送時說好「半小時沒到就取消訂單」。
- **例外**：非同步方法裡丟出的例外會存在 `Task` 裡，`await` 時再丟出來，所以照常用 `try`／`catch` 接。用 `WhenAll` 等好幾個工作、而且不只一個失敗時，`await` 只會丟出其中一個；全部的例外都在那個 `Task` 的 `Exception.InnerExceptions` 裡。逾時與取消的分辨、逐一檢查每個工作的結果，見[第 22 章](../22-advanced-async/README.zh-TW.md)。

### 範例程式

```csharp
using System.Diagnostics;

// 一件一件做：每件都等它完成才做下一件
var sw = Stopwatch.StartNew();
await BoilWaterAsync();
await ToastBreadAsync();
Console.WriteLine($"依序做完，花了約 {sw.Elapsed.TotalSeconds:F0} 秒\n");

// 同時開始，再一起等：總時間只看最慢的那件
sw.Restart();
Task water = BoilWaterAsync();
Task bread = ToastBreadAsync();
await Task.WhenAll(water, bread);
Console.WriteLine($"同時進行，花了約 {sw.Elapsed.TotalSeconds:F0} 秒\n");

// 有回傳值的非同步方法：Task<T>
string weather = await GetWeatherAsync("台北");
Console.WriteLine(weather);

// WhenAny：同時問兩個氣象站，用先回答的那個
Task<string> stationA = AskStationAsync("A 站", 1500);
Task<string> stationB = AskStationAsync("B 站", 800);
Task<string> firstDone = await Task.WhenAny(stationA, stationB);
Console.WriteLine($"先回答的是 {await firstDone}");

// 取消：CancellationToken 讓呼叫的人可以喊停
using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
try
{
    await DownloadAsync(cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("下載超過 1 秒，已取消");
}

// 例外：await 會把非同步方法裡的例外丟回來，照常用 try/catch 接
Task both = Task.WhenAll(FailAsync("A 站", 300), FailAsync("B 站", 100));
try
{
    await both;
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"await 只丟出其中一個：{ex.Message}");
    Console.WriteLine($"全部的例外共 {both.Exception!.InnerExceptions.Count} 個");
}

async Task BoilWaterAsync()
{
    Console.WriteLine("開始燒水...");
    await Task.Delay(3000);   // 模擬要等 3 秒，等的時候不佔住程式
    Console.WriteLine("水開了");
}

async Task ToastBreadAsync()
{
    Console.WriteLine("開始烤吐司...");
    await Task.Delay(2000);
    Console.WriteLine("吐司好了");
}

async Task<string> GetWeatherAsync(string city)
{
    await Task.Delay(1000);   // 模擬向網路要資料
    return $"{city}：晴，24 度";
}

async Task<string> AskStationAsync(string station, int milliseconds)
{
    await Task.Delay(milliseconds);
    return station;
}

async Task DownloadAsync(CancellationToken token)
{
    for (int i = 1; i <= 5; i++)
    {
        await Task.Delay(400, token);   // 收到取消時，Task.Delay 會丟出例外
        Console.WriteLine($"已下載 {i * 20}%");
    }
}

async Task FailAsync(string station, int milliseconds)
{
    await Task.Delay(milliseconds);
    throw new InvalidOperationException($"{station} 連不上");
}
```

實測結果：依序做約 5 秒，同時進行約 3 秒。第二段「吐司好了」會比「水開了」先印出來，這就是非同步看得見的效果。

後三段依序印出「先回答的是 B 站」（B 站只要 0.8 秒）；「已下載 20%」「已下載 40%」「下載超過 1 秒，已取消」；「await 只丟出其中一個：B 站 連不上」和「全部的例外共 2 個」。時間相關的輸出會隨機器負載略有差異，但在一般電腦上結果應該相同。

### C# 版本小知識

- **`async`／`await`（C# 5.0）**：C# 5 幾乎整個版本都在做這件事，讓非同步成為語言的一部分。
- **`async Main`（C# 7.1）**：程式進入點 `Main` 可以加 `async`。
- **頂層 `await`（C# 9）**：範例程式能在最外層直接寫 `await BoilWaterAsync();`，是因為 C# 9 的頂層陳述式會自動產生 `async` 的進入點。
- **非同步串流 `await foreach`（C# 8）**：每個值都要等一下才拿得到的序列，用 `IAsyncEnumerable<T>` 搭配 `await foreach` 走訪。

```csharp
await foreach (int tick in TicksAsync(3))
{
    Console.Write($"tick{tick} ");
}
```

完整範例見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)，提早離開與取消的行為見[第 22 章](../22-advanced-async/README.zh-TW.md)。

### 常見錯誤

- **忘了 `await`**：呼叫 `BoilWaterAsync();` 後沒有等，程式可能在水開之前就結束，而且編譯器只給警告。把黃色警告當成紅色錯誤看待。
- **想在 `lock` 裡 `await`**：編譯器不允許（CS1996）。有 `await` 的程式碼要一次只讓一個人執行時，改用 `SemaphoreSlim`，見[第 33 章：.NET 的鎖](../../07-advanced-topics/33-locking-in-dotnet/README.zh-TW.md)。
- **用 `ThreadLocal<T>` 或 `[ThreadStatic]` 跨 `await` 傳資料**：`await` 之後的程式可能在另一條執行緒繼續，讀到的是那條執行緒的值。要讓資料跟著 async 流程走，改用 `AsyncLocal<T>`，見[第 34 章：`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`](../../07-advanced-topics/34-lazy-and-thread-local/README.zh-TW.md)。
- **用 `Thread.Sleep` 取代 `Task.Delay`**：`Thread.Sleep` 會真的卡住整個執行緒，就是「站在爐子前什麼都不做」。
- **以為 `async` 等於「開新執行緒」**：入門階段不必深究執行緒，先掌握「等待時不佔住程式」這個觀念就夠。
- **`Stopwatch` 找不到**：要加上第一行 `using System.Diagnostics;`。`using` 是「告訴編譯器去哪個工具區找」。
- **為什麼要這樣寫？** 後端程式大部分時間都在等網路和資料庫，等的時候去服務別的使用者，同一台伺服器就能接更多人。
- **寫 `async void` 方法**：呼叫的人沒辦法 `await` 它，也接不到它丟出的例外。`async void` 只用在事件處理常式（寫法見[第 24 章](../../06-csharp-concepts/24-delegates-and-events/README.zh-TW.md)），其他一律回傳 `Task` 或 `Task<T>`。
- **用 `.Result` 或 `.Wait()` 等結果**：會卡住執行緒，例外還會被包成 `AggregateException`，在 UI 程式裡甚至會死結（原因見[第 22 章](../22-advanced-async/README.zh-TW.md)）。用 `await`。
- **拿到 `CancellationToken` 卻沒有往下傳**：取消只是「請求」，方法要把 token 傳給 `Task.Delay`、`HttpClient` 這類 API，或自己檢查，否則喊停也沒有用。`HttpClient` 該怎麼建立、怎麼設定逾時，見[第 37 章](../../07-advanced-topics/37-ihttpclientfactory/README.zh-TW.md)。
- **在 `async` 程式裡用會卡住執行緒的佇列**：`BlockingCollection<T>` 的 `Take` 會佔住執行緒等資料。生產者和消費者都是 `async` 時改用 `Channel<T>`，見[第 32 章](../../07-advanced-topics/32-producer-consumer-queues/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：非同步程式設計](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/)
- [Microsoft Learn：使用 async 與 await 的工作非同步程式設計（TAP）模型](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/task-asynchronous-programming-model)
- [Microsoft Learn：Task.WhenAll 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.task.whenall)
- [Microsoft Learn：Stopwatch 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.diagnostics.stopwatch)
- [.NET 部落格：How Async/Await Really Works in C#（Stephen Toub，英文）](https://devblogs.microsoft.com/dotnet/how-async-await-really-works/)
- [Microsoft Learn：在非同步工作完成時進行處理（WhenAny）](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/start-multiple-async-tasks-and-process-them-as-they-complete)
- [Microsoft Learn：Task.WhenAny 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.task.whenany)
- [Microsoft Learn：取消工作清單](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/cancel-an-async-task-or-a-list-of-tasks)
- [Microsoft Learn：受控執行緒中的取消](https://learn.microsoft.com/zh-tw/dotnet/standard/threading/cancellation-in-managed-threads)
- [Microsoft Learn：非同步傳回型別（含 async void）](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/async-return-types)
- [Microsoft Learn：例外處理（工作平行程式庫）](https://learn.microsoft.com/zh-tw/dotnet/standard/parallel-programming/exception-handling-task-parallel-library)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 05-asynchronous-programming/21-async-await
dotnet run
```

---

[← 上一章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../22-advanced-async/README.zh-TW.md)
