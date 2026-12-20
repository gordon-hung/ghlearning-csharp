# Chapter 13: async/await Basics

English ｜ [繁體中文](README.zh-TW.md)

Asynchronous code lets the program do other things while it "waits". You'll need it later for Web APIs, reading files and talking to databases.

### At a glance

- The difference between "synchronous" and "asynchronous"
- `async Task` and `async Task<T>` methods, and waiting for results with `await`
- Running several things at once with `Task.WhenAll`, and comparing the time taken with `Stopwatch`

### Concepts

**Analogy: making breakfast.** Someone who doesn't know async stands at the stove waiting for the water to boil (doing nothing), and only puts the bread in the toaster once the water has boiled. Someone who does know async starts the kettle, then goes to put the bread in, waiting on both at once. The total time is only as long as the slowest task.

- `async`: marks "this method contains something to wait for".
- `await`: "wait for the result here, but don't hold up the program while waiting".
- `Task`: an "order ticket" that stands for work in progress; `Task<string>` is an order ticket that will give you a string.
- `Task.Delay(3000)` "simulates" a job that takes 3 seconds; in real code it would be downloading a page, querying a database, or something else you truly have to wait for.
- Async method names conventionally end in `Async`.

Key difference: `await A(); await B();` means "finish A, then start B". Hold both order tickets first (`Task a = A(); Task b = B();`), then `await Task.WhenAll(a, b)`; only that runs them at the same time.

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

Measured result: doing them one after another takes about 5 seconds; doing them at the same time takes about 3 seconds. In the second part "吐司好了" (toast is ready) prints before "水開了" (water has boiled): asynchrony you can actually see.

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

See the full example in [Chapter 16](../16-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Forgetting `await`**: calling `BoilWaterAsync();` without waiting may let the program end before the water boils, and the compiler only gives a warning. Treat yellow warnings like red errors.
- **Trying to `await` inside a `lock`**: the compiler rejects it (CS1996). When code that awaits needs to run one caller at a time, use `SemaphoreSlim`; see [Advanced 2: Locking in .NET](../../advanced/02-locking-in-dotnet/README.md).
- **Passing data across `await` in a `ThreadLocal<T>` or `[ThreadStatic]` field**: code after `await` may continue on another thread and then reads that thread's value. To make data follow the async flow, use `AsyncLocal<T>`; see [Advanced 3: `Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>`](../../advanced/03-lazy-and-thread-local/README.md).
- **Using `Thread.Sleep` instead of `Task.Delay`**: `Thread.Sleep` really blocks the whole thread; that's "standing at the stove doing nothing".
- **Thinking `async` means "start a new thread"**: there's no need to dig into threads at this stage. Get the idea "don't hold up the program while waiting" solid first.
- **`Stopwatch` not found**: add `using System.Diagnostics;` as the first line. `using` means "tell the compiler which toolbox to look in".
- **Why write it this way?** Back-end programs spend most of their time waiting on the network and the database; serving other users during that wait lets the same server handle more people.

### Sources and further reading

- [Microsoft Learn: Asynchronous programming](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/)
- [Microsoft Learn: The Task Asynchronous Programming (TAP) model with async and await](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/task-asynchronous-programming-model)
- [Microsoft Learn: Task.WhenAll method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.whenall)
- [Microsoft Learn: Stopwatch class](https://learn.microsoft.com/dotnet/api/system.diagnostics.stopwatch)
- [.NET Blog: How Async/Await Really Works in C# (Stephen Toub)](https://devblogs.microsoft.com/dotnet/how-async-await-really-works/)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/13-async-await
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../12-exception-handling/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../14-final-project-ledger/README.md)
