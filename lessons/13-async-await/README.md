# 第 13 課：非同步 async/await 基礎

**Lesson 13: async/await Basics**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

非同步讓程式在「等」的時候可以去做別的事，是之後寫 Web API、讀檔案、連資料庫一定會用到的寫法。

### 本課目標

- 用生活例子說出「同步」和「非同步」的差別
- 寫出 `async Task` 與 `async Task<T>` 方法，並用 `await` 等待結果
- 用 `Task.WhenAll` 同時進行多件事，並用 `Stopwatch` 比較花費時間

### 講解重點

**比喻：做早餐。** 不懂非同步的人：站在爐子前等水開（什麼都不做），水開了才去烤吐司。懂非同步的人：按下煲水，接著就去放吐司，兩件事一起等。總時間只看最慢的那件。

- `async`：標記「這個方法裡面會有需要等的事」。
- `await`：「在這裡等結果，但等的時候不佔住程式」。
- `Task`：一張「取餐單」，代表一件進行中的工作；`Task<string>` 是會拿到一個字串的取餐單。
- `Task.Delay(3000)` 用來「模擬」要等 3 秒的工作，實務上換成下載網頁、查資料庫等真正要等的事。
- 非同步方法的名稱習慣以 `Async` 結尾。

關鍵差別：`await A(); await B();` 是「做完 A 再開始 B」。先把兩張取餐單拿在手上（`Task a = A(); Task b = B();`），再 `await Task.WhenAll(a, b)`，才是同時進行。

### 示範程式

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

實測結果：依序做約 5 秒，同時進行約 3 秒。第二段「吐司好了」會比「水開了」先印出來，這是讓學生「看見」非同步的最好時機。

### 常見錯誤與教學提醒

- **忘了 `await`**：呼叫 `BoilWaterAsync();` 後沒有等，程式可能在水開之前就結束，而且編譯器只給警告。請學生把黃色警告當成紅色錯誤看待。
- **用 `Thread.Sleep` 取代 `Task.Delay`**：`Thread.Sleep` 會真的卡住整個執行緒，就是「站在爐子前什麼都不做」。
- **以為 `async` 等於「開新執行緒」**：對新手不必深談執行緒。穩住「等待時不佔住程式」這個觀念就夠。
- **`Stopwatch` 找不到**：要加上第一行 `using System.Diagnostics;`。順便介紹 `using` 是「告訴編譯器去哪個工具區找」。
- 這堂課重點在「看得懂、會用」，不在原理。若學生問「為什麼要這樣」，答案是：後端程式大部分時間都在等網路和資料庫，等的時候去服務別的使用者，同一台伺服器就能接更多人。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/13-async-await
dotnet run
```

## English

Asynchronous code lets the program do other things while it "waits". You'll need it later for Web APIs, reading files and talking to databases.

### Lesson goals

- Explain the difference between "synchronous" and "asynchronous" with an everyday example
- Write `async Task` and `async Task<T>` methods and wait for their results with `await`
- Run several things at once with `Task.WhenAll`, and compare the time taken with `Stopwatch`

### Key ideas

**Analogy: making breakfast.** Someone who doesn't know async stands at the stove waiting for the water to boil (doing nothing), and only puts the bread in the toaster once the water has boiled. Someone who does know async starts the kettle, then goes to put the bread in, waiting on both at once. The total time is only as long as the slowest task.

- `async`: marks "this method contains something to wait for".
- `await`: "wait for the result here, but don't hold up the program while waiting".
- `Task`: an "order ticket" that stands for work in progress; `Task<string>` is an order ticket that will give you a string.
- `Task.Delay(3000)` "simulates" a job that takes 3 seconds; in real code it would be downloading a page, querying a database, or something else you truly have to wait for.
- Async method names conventionally end in `Async`.

Key difference: `await A(); await B();` means "finish A, then start B". Hold both order tickets first (`Task a = A(); Task b = B();`), then `await Task.WhenAll(a, b)`; only that runs them at the same time.

### Demo code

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

Measured result: doing them one after another takes about 5 seconds; doing them at the same time takes about 3 seconds. In the second part "吐司好了" (toast is ready) prints before "水開了" (water has boiled), the best moment to let students "see" asynchrony.

### Common mistakes and teaching tips

- **Forgetting `await`**: calling `BoilWaterAsync();` without waiting may let the program end before the water boils, and the compiler only gives a warning. Ask students to treat yellow warnings like red errors.
- **Using `Thread.Sleep` instead of `Task.Delay`**: `Thread.Sleep` really blocks the whole thread; that's "standing at the stove doing nothing".
- **Thinking `async` means "start a new thread"**: there's no need to go deep into threads with beginners. Keep the idea "don't hold up the program while waiting" solid, and that's enough.
- **`Stopwatch` not found**: add `using System.Diagnostics;` as the first line. Use it to introduce `using` as "telling the compiler which toolbox to look in".
- The focus of this lesson is "able to read it and use it", not the theory. If students ask "why do it this way", the answer is: back-end programs spend most of their time waiting on the network and the database; serving other users during that wait lets the same server handle more people.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/13-async-await
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 12 課 / Lesson 12](../12-exception-handling/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 14 課 / Lesson 14 →](../14-final-project-ledger/README.md)
