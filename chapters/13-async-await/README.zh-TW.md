# 第 13 章：非同步 async/await 基礎

[English](README.md) ｜ 繁體中文

非同步讓程式在「等」的時候可以去做別的事，是之後寫 Web API、讀檔案、連資料庫一定會用到的寫法。

### 重點摘要

- 「同步」和「非同步」的差別
- `async Task` 與 `async Task<T>` 方法，以及用 `await` 等待結果
- 用 `Task.WhenAll` 同時進行多件事，並用 `Stopwatch` 比較花費時間

### 觀念講解

**比喻：做早餐。** 不懂非同步的人：站在爐子前等水開（什麼都不做），水開了才去烤吐司。懂非同步的人：按下煲水，接著就去放吐司，兩件事一起等。總時間只看最慢的那件。

- `async`：標記「這個方法裡面會有需要等的事」。
- `await`：「在這裡等結果，但等的時候不佔住程式」。
- `Task`：一張「取餐單」，代表一件進行中的工作；`Task<string>` 是會拿到一個字串的取餐單。
- `Task.Delay(3000)` 用來「模擬」要等 3 秒的工作，實務上換成下載網頁、查資料庫等真正要等的事。
- 非同步方法的名稱習慣以 `Async` 結尾。

關鍵差別：`await A(); await B();` 是「做完 A 再開始 B」。先把兩張取餐單拿在手上（`Task a = A(); Task b = B();`），再 `await Task.WhenAll(a, b)`，才是同時進行。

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
```

實測結果：依序做約 5 秒，同時進行約 3 秒。第二段「吐司好了」會比「水開了」先印出來，這就是非同步看得見的效果。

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

完整範例見 [第 16 章](../16-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **忘了 `await`**：呼叫 `BoilWaterAsync();` 後沒有等，程式可能在水開之前就結束，而且編譯器只給警告。把黃色警告當成紅色錯誤看待。
- **想在 `lock` 裡 `await`**：編譯器不允許（CS1996）。有 `await` 的程式碼要一次只讓一個人執行時，改用 `SemaphoreSlim`，見[進階篇 第 2 篇：.NET 的鎖](../../advanced/02-locking-in-dotnet/README.zh-TW.md)。
- **用 `ThreadLocal<T>` 或 `[ThreadStatic]` 跨 `await` 傳資料**：`await` 之後的程式可能在另一條執行緒繼續，讀到的是那條執行緒的值。要讓資料跟著 async 流程走，改用 `AsyncLocal<T>`，見[進階篇 第 3 篇：`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`](../../advanced/03-lazy-and-thread-local/README.zh-TW.md)。
- **用 `Thread.Sleep` 取代 `Task.Delay`**：`Thread.Sleep` 會真的卡住整個執行緒，就是「站在爐子前什麼都不做」。
- **以為 `async` 等於「開新執行緒」**：入門階段不必深究執行緒，先掌握「等待時不佔住程式」這個觀念就夠。
- **`Stopwatch` 找不到**：要加上第一行 `using System.Diagnostics;`。`using` 是「告訴編譯器去哪個工具區找」。
- **為什麼要這樣寫？** 後端程式大部分時間都在等網路和資料庫，等的時候去服務別的使用者，同一台伺服器就能接更多人。

### 資料來源與延伸閱讀

- [Microsoft Learn：非同步程式設計](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/)
- [Microsoft Learn：使用 async 與 await 的工作非同步程式設計（TAP）模型](https://learn.microsoft.com/zh-tw/dotnet/csharp/asynchronous-programming/task-asynchronous-programming-model)
- [Microsoft Learn：Task.WhenAll 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.task.whenall)
- [Microsoft Learn：Stopwatch 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.diagnostics.stopwatch)
- [.NET 部落格：How Async/Await Really Works in C#（Stephen Toub，英文）](https://devblogs.microsoft.com/dotnet/how-async-await-really-works/)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/13-async-await
dotnet run
```

---

[← 上一章](../12-exception-handling/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../14-final-project-ledger/README.zh-TW.md)
