# Chapter 27: Advanced async (cancellation, `ValueTask`, async streams and deadlocks)

English ｜ [繁體中文](README.zh-TW.md)

Once you can use `async`/`await`, what really causes trouble in back-end code is usually in the details: a timeout that looks the same as a user cancelling, one failure among several tasks, too many queries sent to the database at once, or a single `.Result` that freezes the whole program. This chapter continues from [Chapter 26](../26-async-await/README.md): it reproduces each of these with a runnable example, then shows how to handle it.

### At a glance

- Combine a timeout with the user's cancellation using `CreateLinkedTokenSource`, and tell them apart with an exception filter
- `WaitAsync` only stops waiting; the original work keeps running
- When a task in `Task.WhenAll` fails, the other results are still there to inspect; `Task.WhenEach` lets you handle whichever finishes first
- Limit how many operations run at once with `Parallel.ForEachAsync`
- `ValueTask<T>` suits methods whose result is often already available, and can only be awaited once; `Task<T>` remains the default
- `IAsyncEnumerable<T>` delivers data one item at a time, and leaving early means the rest is never queried
- Don't wait for async work with `.Result` or `.Wait()`: with a `SynchronizationContext` it deadlocks, and without one it still ties up a thread
- `ConfigureAwait(false)` belongs in libraries; application code usually doesn't need it

### Concepts

**Analogy:** think of a `SynchronizationContext` as a counter with a single clerk. The clerk sends an order to the kitchen (starts async work). The right thing to do is to serve other customers and come back when the food is ready (`await`). Suppose instead the clerk stands at the hatch and waits (`.Wait()`), while the kitchen insists that an order is only finished once the clerk signs for it back at the counter. The clerk waits for the food, the food waits for the clerk, and neither ever moves. That is a deadlock.

#### Cancellation: telling a timeout from a user's request

Back-end code often has two reasons to cancel: the user closed the page, or the query took too long. `CancellationTokenSource.CreateLinkedTokenSource` combines two tokens into one, and the work stops when either is cancelled.

Both cases throw `OperationCanceledException`, but they need different handling: a timeout should be reported or retried, while a user's cancellation needs nothing more. The example uses `catch ... when` to check which source fired. It turns a timeout into a `TimeoutException`, and lets a user's cancellation propagate unchanged.

For an older API that doesn't accept a `CancellationToken`, you can use `WaitAsync(timeout)`, but that only stops waiting. The example prints that the original work hasn't stopped, and later it does finish. Until then, any connection or memory it uses isn't released. So whenever an API accepts a token, pass one.

#### `Task.WhenAll`: one fails, the others are still there

`WhenAll` reports only when **all** tasks have ended. A failure doesn't make it stop early, and doesn't cancel the others. `await` throws just one of the exceptions, but you still hold every `Task`, so you can check each one's `IsCompletedSuccessfully` and `Exception`.

The example uses `ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing)` (since .NET 8) to wait for everything to end without throwing, then looks at the results one by one. This option only works on a `Task` without a result, hence the cast. Reading `.Result` from a `Task` that has definitely completed doesn't block, and is one of the few good times to use it.

To handle whichever finishes first, use `Task.WhenEach` (since .NET 9) with `await foreach`, instead of writing your own loop around `WhenAny`.

#### Limiting how much runs at once

With ten thousand ids, `Task.WhenAll(ids.Select(QueryAsync))` sends ten thousand queries at once and quickly runs out of database connections. `Parallel.ForEachAsync` sets a limit with `MaxDegreeOfParallelism`, and starts the next item only when one finishes.

When the two sides run at different speeds and work needs to queue up, use the `Channel<T>` from [Chapter 39](../../07-advanced-topics/39-producer-consumer-queues/README.md). To limit just one small section of code, use the `SemaphoreSlim` from [Chapter 40](../../07-advanced-topics/40-locking-in-dotnet/README.md).

#### `ValueTask<T>`: when the result is often already there

An `async` method that returns `Task<T>` usually has to create an object on the managed heap. If a method can answer immediately most of the time (a cache hit, for example), it can return `ValueTask<T>` instead, which wraps the result directly in a struct with no `Task` to create.

The price is a set of restrictions. A given `ValueTask<T>`:

- can only be awaited once; you can't store it and await it again.
- can't be awaited from two places at the same time.
- can't have its `.Result` read before it completes.

If you need any of these, call `AsTask()` once to turn it into a `Task<T>`. The official advice is to **use `Task<T>` by default** and switch to `ValueTask<T>` only when measurements show that allocations are a problem.

#### `IAsyncEnumerable<T>`: one item at a time

Returning `Task<List<T>>` means waiting for all the data before processing any of it, and holding all of it in memory. `IAsyncEnumerable<T>` with `yield return` hands over each item as it arrives.

The example's orders come in three pages. It leaves with `break` at order 3, so page 3 is never queried, and the `finally` block still runs and closes the connection.

To cancel, the caller passes a token with `.WithCancellation(token)`, and the method only receives it if its parameter is marked `[EnumeratorCancellation]`. The example cancels while handling order 1, yet order 2 is still printed: both orders of page 1 had already arrived, and the token is only checked by the `Task.Delay` that queries page 2. Cancellation is a request, and code stops when it checks.

#### Deadlocks and `ConfigureAwait`

By default `await` remembers the current `SynchronizationContext` and continues in it afterwards. The UI threads of WinForms and WPF have one, which is why you can update the screen right after an `await`. Console programs and ASP.NET Core don't.

The example uses `SingleThreadContext` to simulate an environment with only one thread, and tries three versions:

| Code | Result | Why |
| --- | --- | --- |
| `LoadAsync().Wait(500)` | Doesn't complete | The only thread waits for the work, and the work waits for that thread |
| `LoadWithoutContextAsync().Wait(5000)` | Completes | `ConfigureAwait(false)` lets the second half continue on the thread pool |
| `await LoadAsync()` | Completes | The thread is released while waiting |

The example can only go on because its `Wait` has a time limit. A `.Wait()` or `.Result` without one would hang forever.

**Which one should you use?** The right fix is the third: `await` all the way. With the second, a single `await` missing it anywhere along the call path brings the deadlock back, so it isn't a license to use `.Result`.

- **Writing a library**: you don't know who will call it, so add `ConfigureAwait(false)` to every `await`.
- **Writing an application**: UI code needs to return to the UI thread, so don't add it. ASP.NET Core has no `SynchronizationContext`, so it makes no difference and is usually left out.

**ASP.NET Core doesn't deadlock this way, but `.Result` is still wrong there**: every waiting request ties up a thread-pool thread. With enough requests the threads run out and every request slows down. This is called thread pool starvation.

### Example code

Comments and output are in Traditional Chinese:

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

Output:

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

In order, the output shows: a query that completes, one that times out and one the user cancels, then an old API that keeps running after `WaitAsync` gives up; the results of three tasks, one of which failed, and three more in the order they finish (快 fast, 中 medium, 慢 slow); that no more than 3 of 12 items ran at once; a first price lookup that has to wait and a second that is answered immediately, with one database query in total; the async stream left early at order 3, then cancelled; and the three versions on the single-threaded context: blocked, completed, and completed on the same thread.

The timings leave some margin, so the results should be the same on an ordinary computer. On a very busy machine, the lines that depend on time may differ.

### C# version notes

- **Exception filters with `when` (C# 6.0)**: in `catch (...) when (condition)`, the exception isn't caught if the condition is false. Used here to tell the reasons for cancellation apart. See [Chapter 21](../../03-whats-new/21-csharp-versions-1-to-6/README.md).
- **Generalized async return types (C# 7.0)**: from this version `async` methods can return types other than `Task`, which is what allows `ValueTask<T>` on an `async` method.
- **Async streams (C# 8)**: `IAsyncEnumerable<T>`, `await foreach`, and `yield return` in `async` methods. The same version added `await using`, which releases objects that implement `IAsyncDisposable`.

For the C# 7.0 and C# 8 features, see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md). `WaitAsync` and `Parallel.ForEachAsync` (.NET 6), `ConfigureAwaitOptions` (.NET 8) and `Task.WhenEach` (.NET 9) are .NET APIs and don't depend on the C# version.

### Common mistakes

- **Mixing `.Result` or `.Wait()` into async code**: it works in testing, deadlocks in a UI program, and slows a server down under load. Use `await` all the way to the outermost caller.
- **Getting around a deadlock with `Task.Run(...).Result`**: it doesn't deadlock, but it now ties up two threads and makes thread pool starvation worse.
- **Treating a timeout as a user's cancellation**: if `catch (OperationCanceledException)` simply ignores it, timeouts vanish silently and nobody knows the queries keep failing.
- **Not disposing a `CancellationTokenSource`**: a source with a time limit holds a timer, and a linked source is registered on the original tokens. Use `using`.
- **Expecting `WaitAsync` to stop the work**: it only stops waiting. If you keep timing out and retrying, a lot of work may pile up in the background.
- **Expecting everything to stop when `WhenAll` fails**: the other tasks run to the end. To stop them together, share one `CancellationTokenSource` and call `Cancel()` when one fails.
- **Storing a `ValueTask` and awaiting it twice**: it sometimes happens to work, then gives wrong results or exceptions when the implementation changes. Analyzer rule CA2012 catches some cases.
- **Leaving `[EnumeratorCancellation]` off the token of an `IAsyncEnumerable<T>` method**: the token passed to `WithCancellation` never arrives. The compiler gives warning CS8425.
- **Wrapping database queries in `Task.Run` in ASP.NET Core**: requests already run on the thread pool, so this only adds a thread switch. Keep `Task.Run` for heavy computation that mustn't block a UI.
- **Fire and forget (calling without waiting)**: nobody sees the exceptions, and the work is cut off when the program shuts down. For background work, put it in a queue from [Chapter 39](../../07-advanced-topics/39-producer-consumer-queues/README.md) and let a dedicated consumer run it (write it as a `BackgroundService`; see [Chapter 43](../../07-advanced-topics/43-generic-host/README.md)).

### Sources and further reading

- [Microsoft Learn: Asynchronous programming scenarios](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/async-scenarios)
- [Microsoft Learn: Common async/await bugs](https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/common-async-bugs)
- [Microsoft Learn: How to listen for multiple cancellation requests](https://learn.microsoft.com/dotnet/standard/threading/how-to-listen-for-multiple-cancellation-requests) (linking several tokens)
- [Microsoft Learn: Task.WaitAsync method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.waitasync), [Task.WhenEach method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.wheneach), [Parallel.ForEachAsync method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.parallel.foreachasync)
- [Microsoft Learn: ValueTask&lt;TResult&gt; struct](https://learn.microsoft.com/dotnet/api/system.threading.tasks.valuetask-1) (the restrictions, and the advice to use `Task` by default)
- [Microsoft Learn: Generate and consume async streams](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/generate-consume-asynchronous-stream)
- [Microsoft Learn: Debug ThreadPool starvation](https://learn.microsoft.com/dotnet/core/diagnostics/debug-threadpool-starvation)
- [Microsoft Learn: ASP.NET Core best practices](https://learn.microsoft.com/aspnet/core/fundamentals/best-practices) (avoiding blocking calls and unnecessary `Task.Run`)
- Microsoft Learn analyzer rules: [CA2007](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2007) (`ConfigureAwait`), [CA2012](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2012) (`ValueTask`), [CA2016](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2016) (passing `CancellationToken` on)
- [.NET Blog: ConfigureAwait FAQ (Stephen Toub)](https://devblogs.microsoft.com/dotnet/configureawait-faq/)
- [.NET Blog: Understanding the Whys, Whats, and Whens of ValueTask (Stephen Toub)](https://devblogs.microsoft.com/dotnet/understanding-the-whys-whats-and-whens-of-valuetask/)

All links were opened and checked on 2026-12-31. The deadlock, leaving a stream early, and the cancellation and timeout behavior were all confirmed by running the example on Windows.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). The whole run takes about 2 seconds.

```
cd 05-asynchronous-programming/27-advanced-async
dotnet run
```

---

[← Previous](../26-async-await/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../06-csharp-concepts/28-methods/README.md)
