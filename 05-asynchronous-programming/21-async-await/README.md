# Chapter 21: async/await Basics

English ｜ [繁體中文](README.zh-TW.md)

Asynchronous code lets the program do other things while it "waits". You'll need it later for Web APIs, reading files and talking to databases.

### At a glance

- The difference between "synchronous" and "asynchronous"
- `async Task` and `async Task<T>` methods, and waiting for results with `await`
- Running several things at once with `Task.WhenAll`, and comparing the time taken with `Stopwatch`
- `Task.WhenAny`: carry on with whichever finishes first
- Cancelling work that takes too long with a `CancellationToken`
- Exceptions in async methods: `await` rethrows them, so `try`/`catch` works as usual

### Concepts

**Analogy: making breakfast.** Someone who doesn't know async stands at the stove waiting for the water to boil (doing nothing), and only puts the bread in the toaster once the water has boiled. Someone who does know async starts the kettle, then goes to put the bread in, waiting on both at once. The total time is only as long as the slowest task.

- `async`: marks "this method contains something to wait for".
- `await`: "wait for the result here, but don't hold up the program while waiting".
- `Task`: an "order ticket" that stands for work in progress; `Task<string>` is an order ticket that will give you a string.
- `Task.Delay(3000)` "simulates" a job that takes 3 seconds; in real code it would be downloading a page, querying a database, or something else you truly have to wait for.
- Async method names conventionally end in `Async`.

Key difference: `await A(); await B();` means "finish A, then start B". Hold both order tickets first (`Task a = A(); Task b = B();`), then `await Task.WhenAll(a, b)`; only that runs them at the same time.

**WhenAny, cancellation and exceptions:**

- **`Task.WhenAny`**: `WhenAll` means "continue when all are done"; `WhenAny` means "continue when any one is done", and returns the `Task` that finished first. Analogy: call two taxis at once and take whichever arrives first. Note that the other task doesn't stop; it keeps running to completion.
- **Cancellation**: the caller creates a `CancellationTokenSource` (which can cancel itself automatically after a few seconds) and passes its `Token` into the async method; the method passes the token on to APIs that support cancellation, such as `Task.Delay`. When time is up, the waiting `Task.Delay` throws `OperationCanceledException`, and the caller catches it to learn "this was cancelled". Analogy: ordering delivery with "cancel the order if it's not here in half an hour".
- **Exceptions**: an exception thrown in an async method is stored in its `Task` and thrown again at `await`, so `try`/`catch` works as usual. When you wait on several tasks with `WhenAll` and more than one fails, `await` throws only one of them; all the exceptions are in that `Task`'s `Exception.InnerExceptions`. For telling timeouts from cancellation, and checking each task's result, see [Chapter 22](../22-advanced-async/README.md).

### Example code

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

Measured result: doing them one after another takes about 5 seconds; doing them at the same time takes about 3 seconds. In the second part "吐司好了" (toast is ready) prints before "水開了" (water has boiled): asynchrony you can actually see.

The last three parts print "先回答的是 B 站" (station B answered first; it only takes 0.8 seconds); "已下載 20%", "已下載 40%" (downloaded 20%, 40%) and "下載超過 1 秒，已取消" (download took over 1 second, cancelled); then "await 只丟出其中一個：B 站 連不上" (await throws only one of them: station B unreachable) and "全部的例外共 2 個" (2 exceptions in total). Timing-related output can vary slightly with machine load, but on an ordinary computer the result should be the same.

### C# version notes

- **`async`/`await` (C# 5.0)**: almost all of C# 5 went into this, making asynchrony part of the language.
- **`async Main` (C# 7.1)**: the program entry point `Main` can be `async`.
- **Top-level `await` (C# 9)**: the example code can write `await BoilWaterAsync();` at the top level because C# 9 top-level statements generate an `async` entry point automatically.
- **Async streams with `await foreach` (C# 8)**: a sequence whose values each take a moment to arrive is an `IAsyncEnumerable<T>`, walked through with `await foreach`.

```csharp
await foreach (int tick in TicksAsync(3))
{
    Console.Write($"tick{tick} ");
}
```

See the full example in [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Forgetting `await`**: calling `BoilWaterAsync();` without waiting may let the program end before the water boils, and the compiler only gives a warning. Treat yellow warnings like red errors.
- **Trying to `await` inside a `lock`**: the compiler rejects it (CS1996). When code that awaits needs to run one caller at a time, use `SemaphoreSlim`; see [Chapter 33: Locking in .NET](../../07-advanced-topics/33-locking-in-dotnet/README.md).
- **Passing data across `await` in a `ThreadLocal<T>` or `[ThreadStatic]` field**: code after `await` may continue on another thread and then reads that thread's value. To make data follow the async flow, use `AsyncLocal<T>`; see [Chapter 34: `Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>`](../../07-advanced-topics/34-lazy-and-thread-local/README.md).
- **Using `Thread.Sleep` instead of `Task.Delay`**: `Thread.Sleep` really blocks the whole thread; that's "standing at the stove doing nothing".
- **Thinking `async` means "start a new thread"**: there's no need to dig into threads at this stage. Get the idea "don't hold up the program while waiting" solid first.
- **`Stopwatch` not found**: add `using System.Diagnostics;` as the first line. `using` means "tell the compiler which toolbox to look in".
- **Why write it this way?** Back-end programs spend most of their time waiting on the network and the database; serving other users during that wait lets the same server handle more people.
- **Writing `async void` methods**: the caller can't `await` them and can't catch the exceptions they throw. Use `async void` only for event handlers (see [Chapter 24](../../06-csharp-concepts/24-delegates-and-events/README.md) for how); everywhere else return `Task` or `Task<T>`.
- **Waiting with `.Result` or `.Wait()`**: it blocks the thread, and exceptions get wrapped in an `AggregateException`; in a UI program it can even deadlock (see [Chapter 22](../22-advanced-async/README.md) for why). Use `await`.
- **Receiving a `CancellationToken` but not passing it on**: cancellation is only a request. The method has to pass the token to APIs such as `Task.Delay` or `HttpClient`, or check it itself; otherwise calling stop does nothing. For how to create an `HttpClient` and set timeouts, see [Chapter 37](../../07-advanced-topics/37-ihttpclientfactory/README.md).
- **Using a thread-blocking queue in `async` code**: `BlockingCollection<T>`'s `Take` holds a thread while it waits for data. When both producer and consumer are `async`, use `Channel<T>` instead; see [Chapter 32](../../07-advanced-topics/32-producer-consumer-queues/README.md).

### Sources and further reading

- [Microsoft Learn: Asynchronous programming](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/)
- [Microsoft Learn: The Task Asynchronous Programming (TAP) model with async and await](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/task-asynchronous-programming-model)
- [Microsoft Learn: Task.WhenAll method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.whenall)
- [Microsoft Learn: Stopwatch class](https://learn.microsoft.com/dotnet/api/system.diagnostics.stopwatch)
- [.NET Blog: How Async/Await Really Works in C# (Stephen Toub)](https://devblogs.microsoft.com/dotnet/how-async-await-really-works/)
- [Microsoft Learn: Process asynchronous tasks as they complete (WhenAny)](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/start-multiple-async-tasks-and-process-them-as-they-complete)
- [Microsoft Learn: Task.WhenAny method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.whenany)
- [Microsoft Learn: Cancel a list of tasks](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/cancel-an-async-task-or-a-list-of-tasks)
- [Microsoft Learn: Cancellation in managed threads](https://learn.microsoft.com/dotnet/standard/threading/cancellation-in-managed-threads)
- [Microsoft Learn: Async return types (including async void)](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/async-return-types)
- [Microsoft Learn: Exception handling (Task Parallel Library)](https://learn.microsoft.com/dotnet/standard/parallel-programming/exception-handling-task-parallel-library)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 05-asynchronous-programming/21-async-await
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../../04-linq/20-dictionary-and-linq/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../22-advanced-async/README.md)
