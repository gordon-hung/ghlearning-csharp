# Chapter 32: `Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>`

English ｜ [繁體中文](README.zh-TW.md)

Some objects are expensive to create, so it pays to wait until they are first needed; this is lazy initialization. As soon as several threads want the object at once, you have to decide whether it must be created only once and what happens when creating it fails. And when each thread needs its own copy, you are dealing with thread-local data. This note compares the .NET tools for both, `Lazy<T>`, `LazyInitializer` and `ThreadLocal<T>`, and contrasts them with `[ThreadStatic]` and `AsyncLocal<T>`.

Background: [Chapter 21 async/await](../../05-asynchronous-programming/21-async-await/README.md), [Chapter 31: Locking in .NET](../31-locking-in-dotnet/README.md).

### At a glance

- `Lazy<T>`: creates the value on the first read of `Value`. `ExecutionAndPublication` (the default) runs the factory only once; `PublicationOnly` lets several threads run the factory at the same time and keeps the first result to finish; `None` takes no lock. Exceptions are cached when you pass a factory and the mode is `ExecutionAndPublication` or `None`; the constructors without a factory and `PublicationOnly` don't cache them
- `LazyInitializer.EnsureInitialized`: initializes a field directly, without allocating a `Lazy<T>` wrapper. The overload that takes only the target takes no lock, so the factory may run several times and only the first result is kept; to guarantee a single run, use the overload with a `ref bool` and a `syncLock`. Exceptions are not cached
- `ThreadLocal<T>`: one copy per thread, with the factory run once per thread; must be disposed; `Values` works only with `trackAllValues: true`; when the thread pool reuses a thread, values left by the previous work item are still there; code after `await` may run on another thread, so use `AsyncLocal<T>` across `await`
- `[ThreadStatic]`: an initializer on the field declaration only takes effect on one thread; every other thread sees the default value
- `Parallel.For`/`ForEach` have built-in overloads for thread-local state; and finally, how to choose

### Concepts

**Analogy:** lazy initialization is the office coffee machine: nobody turns it on first thing in the morning; the first person who wants coffee does. `ExecutionAndPublication` is a note on the door saying "warming up, please wait", so everyone else waits for the first person and then shares the machine. `PublicationOnly` is everyone switching on a machine of their own at the same time; the first one ready becomes the shared machine and the rest are put away. `None` has no rules at all, which only works in a one-person office. `ThreadLocal<T>` is a coffee machine on every desk, and `AsyncLocal<T>` is a travel mug you carry with you: change desks (change threads) and it is still in your hand.

#### `Lazy<T>` and the three thread-safety modes

`Lazy<T>` wraps a factory that knows how to create the value. The factory runs the first time `Value` is read, and the same value is returned from then on; `IsValueCreated` tells you whether it has been created yet. Without a factory, `T`'s parameterless constructor is used.

What happens when several threads read `Value` for the first time at once depends on the `LazyThreadSafetyMode`:

| Mode | How to select it | How often the factory runs | Good for |
| --- | --- | --- | --- |
| `ExecutionAndPublication` | the default, or `isThreadSafe: true` | once; the other threads wait for it | most cases, especially expensive factories or factories with side effects |
| `PublicationOnly` | only through the `mode` parameter | possibly once per thread that arrives at the same time; the first result to finish is kept and the others are thrown away | cheap factories without side effects, when threads shouldn't wait for each other |
| `None` | `isThreadSafe: false` | no lock; use it from one thread only | when only one thread is involved, or you synchronize yourself |

The example has 8 threads read `Value` at the same moment with a factory that sleeps for 100 ms: with `ExecutionAndPublication` the factory ran once; with `PublicationOnly` it ran 8 times, but all 8 threads still got the same object.

#### Exception caching in `Lazy<T>`

Whether `Lazy<T>` remembers an exception thrown by the factory depends on how you construct it:

| Construction | Is the exception cached? |
| --- | --- |
| with a factory, mode `ExecutionAndPublication` (including the default) or `None` | yes: every later read of `Value` throws the same exception and the factory never runs again |
| with a factory, mode `PublicationOnly` | no: the next read of `Value` runs the factory again |
| without a factory (parameterless constructor) | no |

Caching means "fail once, fail forever": if the first connection attempt happens during a network outage, that `Lazy<T>` keeps throwing the original exception after the network is back. When you need to retry after a failure, use `PublicationOnly`, `LazyInitializer`, or replace the `Lazy<T>` with a new one after a failure. In the example, the constructor without a factory first throws a `TargetInvocationException`, with the constructor's exception in its `InnerException`, because `Lazy<T>` calls the constructor through `Activator.CreateInstance`.

#### `LazyInitializer.EnsureInitialized`

A `Lazy<T>` is itself an object that holds the value. When a large number of objects need lazy initialization, one extra wrapper each adds up. `LazyInitializer` is a static class that lazily initializes a field you pass by `ref`; the field's type is the value itself, so no wrapper is allocated.

- **The overload with just the target**: `EnsureInitialized(ref target, factory)` treats a `null` field as "not initialized yet", so it only works with reference types. It takes no lock: when several threads arrive at once the factory may run in each of them, only the first result stored into the field is kept and returned to everyone, and the other results are simply dropped without being disposed. In the example the factory ran 8 times and all 8 threads got the same object.
- **The overload with a `ref bool` and a `syncLock`**: `EnsureInitialized(ref target, ref initialized, ref syncLock, factory)` locks on `syncLock` and records the state in `initialized`, so the factory runs only once; if `syncLock` is `null`, it creates the lock object itself. Since it doesn't rely on `null`, it works with value types too. There is also `EnsureInitialized(ref target, ref syncLock, factory)`, which locks but still uses `null` as the marker and so only works with reference types.
- **Exceptions are not cached**: when the factory throws, the field is left as it was, and with the locking overload `initialized` stays `false`, so the next call runs the factory again.
- **A factory that returns `null`**: the two overloads that use `null` as the marker (target only, and target plus `syncLock`) throw `InvalidOperationException`, because storing `null` would mean "not initialized". The `ref bool` overload accepts `null`: it sets `initialized` to `true` and never calls the factory again.

#### `ThreadLocal<T>`

- **One copy per thread**: the first time a thread reads `Value`, the factory runs for that thread, and from then on the thread sees its own copy. In the example 4 threads each read `Value` 3 times and the factory ran 4 times. `Value` can be read and written; without a factory the initial value is `default(T)`. Unlike `Lazy<T>`, exceptions are not cached: if the factory fails on one read, the next read tries again.
- **Dispose it when you are done**: `ThreadLocal<T>` implements `IDisposable`. If you don't call `Dispose`, its resources are only freed when the garbage collector runs its finalizer. Reading `Value` after `Dispose` throws `ObjectDisposedException`, and `Dispose` itself is not thread-safe, so don't call it while other threads are still using the instance.
- **`trackAllValues`**: it defaults to `false`, and reading `Values` then throws `InvalidOperationException`. Pass `trackAllValues: true` to the constructor and `Values` lists the last value stored by every thread that has accessed the instance, including threads that have since exited. Use it when each thread computes its own part and you combine the results at the end.
- **Values survive thread-pool reuse**: a thread-pool thread that finishes one work item goes back and waits for the next. When the pool reuses a thread it does not clear thread-local storage or `[ThreadStatic]` fields, so the next work item may see values left by the previous one. The example runs a few `Task.Run` calls in a row, and one of them starts out reading the "request N" stored by the work item before it. In code that runs on the thread pool, such as `Task.Run` or `Parallel`, clear any per-work-item data you keep in a `ThreadLocal<T>` when you are done.
- **Code after `await` may run on another thread**: and then `ThreadLocal<T>` gives you that thread's value. The example starts on a dedicated thread, continues on a thread-pool thread after `await`, and reads `null` from the `ThreadLocal<T>`. Across `await`, use `AsyncLocal<T>`.

#### `[ThreadStatic]`

Put `[ThreadStatic]` on a `static` field and every thread gets its own copy. The trap is the initializer: in `[ThreadStatic] static int Counter = 1;` the `= 1` only takes effect on the thread that runs the static initialization; every other thread sees `0` (or `null` for reference types). The official documentation advises against initializers on `[ThreadStatic]` fields. With `ThreadLocal<int>(() => 1)`, the factory runs the first time each thread reads the value, so every thread sees `1`.

`[ThreadStatic]` needs no wrapper object and no `Dispose`, and reads as fast as a `Lazy<T>` (see the measurements below). On the other hand it only works on `static` fields, has no factory for initialization, and has the same thread-pool reuse and `await` problems.

#### `AsyncLocal<T>`

An `AsyncLocal<T>` value follows the asynchronous control flow: an async method sees the same value before and after `await`, however many threads it moves between. The value flows down into work the flow starts (`Task.Run`, async methods it calls), but changes made by that child work don't flow back to the caller. In the example the child task sees the `"外層"` set by the outer code, and after the child changes it, the outer code still reads `"外層"`. Typical uses are ambient data that belongs to one request, such as a correlation ID for logging or the current user.

#### Thread-local state in Parallel.For/ForEach

To keep subtotals in a parallel loop you don't need a `ThreadLocal<T>` of your own: `Parallel.For` and `Parallel.ForEach` have overloads with `localInit`, `body` and `localFinally`. `localInit` creates local state for each task, `body` only updates its own copy without any lock, and `localFinally` merges each copy once at the end; only that last step needs `Interlocked` or a lock. In the example, summing 1 to 1,000,000 ran `localInit` only a handful of times; the exact count varies by machine and run.

#### Measured with BenchmarkDotNet

The numbers below come from the BenchmarkDotNet reports produced by [`benchmarks/32-lazy-benchmarks`](../../benchmarks/32-lazy-benchmarks/README.md) in the Release configuration on .NET 11: [reading after initialization](../../benchmarks/32-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md) and [creating and reading for the first time](../../benchmarks/32-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md). Both run on a single thread; the machine and .NET version are recorded at the top of each report.

**Reading once more after initialization** (ratios to the default `Lazy<T>` mode in parentheses; nothing is allocated):

| `Lazy<T>` default | `PublicationOnly` | `None` | `LazyInitializer` | `LazyInitializer` with lock | `ThreadLocal<T>` | `[ThreadStatic]` | `AsyncLocal<T>` |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0.97 ns | 0.96 ns (0.99×) | 1.08 ns (1.12×) | 1.12 ns (1.15×) | 1.10 ns (1.13×) | 1.58 ns (1.63×) | 1.09 ns (1.13×) | 1.89 ns (1.95×) |

**Creating and reading for the first time** (the value itself is one 24 B `object`):

| | Time | Allocated |
| --- | --- | --- |
| `Lazy<T>`, `ExecutionAndPublication` (baseline) | 23.98 ns | 96 B |
| `Lazy<T>`, `PublicationOnly` | 13.29 ns (0.55×) | 64 B |
| `Lazy<T>`, `None` | 10.64 ns (0.44×) | 64 B |
| `LazyInitializer`, target only | 11.62 ns (0.48×) | 24 B |
| `LazyInitializer` with `ref bool` and `syncLock` | 28.27 ns (1.18×) | 48 B |
| Create, read and dispose a `ThreadLocal<T>` | 117.16 ns (4.89×) | 160 B |

- Once initialized, every option reads in 1 to 2 ns, a difference you can ignore; `ThreadLocal<T>` and `AsyncLocal<T>` are slightly slower, and `[ThreadStatic]` is about the same as `Lazy<T>`. Choose by semantics, not by read speed.
- The difference is at creation: the non-locking `LazyInitializer` overload allocates only the value's 24 B, while the default `Lazy<T>` mode allocates another 72 B. With a single `Lazy<T>` that doesn't matter; with thousands of lazily initialized objects, it is the reason to switch to `LazyInitializer`.
- Creating and disposing a `ThreadLocal<T>` is relatively expensive, so create one and reuse it for a long time rather than making a new one each time you need it.

#### How to choose

| Situation | Choice |
| --- | --- |
| One shared object that is expensive to create, created on first use | `Lazy<T>` (the default, `ExecutionAndPublication`) |
| Same, but a failed initialization must be retried | `PublicationOnly` if the factory is cheap and has no side effects; otherwise `LazyInitializer` with a `ref bool` and a `syncLock` |
| Many fields or array elements initialized lazily, without a wrapper object each | `LazyInitializer.EnsureInitialized`; use the locking overload when the factory must run only once |
| One reusable object per thread (for example a scratch buffer that isn't thread-safe) | `ThreadLocal<T>`, disposed when done; if all you need is one `static` field and you'd rather not manage `Dispose`, `[ThreadStatic]`, without an initializer |
| Data that belongs to one request or async flow, with `await` along the way | `AsyncLocal<T>` |
| Subtotals in a parallel loop | the `Parallel.For`/`ForEach` overloads with `localInit`/`localFinally` |

### Example code

The example has six parts and starts 8 threads at the same moment so that races are more likely to show up.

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

Results of one run (thread IDs, which object wins, and the `localInit` count can differ every time):

- **Part 1**: with `ExecutionAndPublication` the factory runs once, with `PublicationOnly` 8 times, and in both cases everyone gets a single object; with `None`, `IsValueCreated` is `False` before the first read. Exception caching: with a factory, `ExecutionAndPublication` and `None` throw the same `InvalidOperationException` on the second read and run the factory only once; `PublicationOnly` succeeds on the second read; the constructor without a factory throws `TargetInvocationException` the first time and succeeds the second time.
- **Part 2**: the `LazyInitializer` overload without a lock runs the factory 8 times and the locking overload once, both handing out a single object; neither caches exceptions, and after a failure the locking overload's `initialized` is still `False`. When the factory returns `null`, the target-only and `syncLock` overloads throw `InvalidOperationException`, while the `ref bool` overload doesn't throw and runs the factory only once.
- **Part 3**: the factory runs 4 times for 4 threads and `Values` lists 4 values; reading `Values` with `trackAllValues: false` throws `InvalidOperationException`, and reading `Value` after `Dispose` throws `ObjectDisposedException`. Usually the second or third `Task.Run` already starts out reading the "請求 N" left by the previous work item (in both the `ThreadLocal<T>` and the `[ThreadStatic]` field).
- **Part 4**: `[ThreadStatic] static int Counter = 1` is `1` on the thread that ran the initialization and `0` on another thread; `ThreadLocal<int>(() => 1)` is `1` on both.
- **Part 5**: the code moves to another thread across `await`; the `AsyncLocal<T>` still holds "小明" while the `ThreadLocal<T>` reads `null`. The child task sees "外層", and after it changes the value the outer code still reads "外層".
- **Part 6**: the `Parallel.For` sum is 500000500000 with `localInit` run only a few to a dozen or so times; the `Parallel.ForEach` letter count is 41.

### Common mistakes

- **Expecting `Lazy<T>` to retry after a failure**: the default mode with a factory caches the exception and throws it forever. For retries, see "How to choose" above.
- **`PublicationOnly` with an expensive factory or one with side effects**: every thread that arrives at the same time runs it, for example each opening a database connection, and only one is kept.
- **Creating disposable resources with the non-locking `LazyInitializer` overload**: the extra objects that lose the race are never disposed. Use the overload with a `ref bool` and a `syncLock`.
- **Using the target-only overload for a value that can be `null`**: a factory that returns `null` throws `InvalidOperationException`. Use the `ref bool` overload when `null` is a valid value.
- **Giving a `[ThreadStatic]` field an initializer**: only one thread sees it; every other thread gets the default value. To give every thread an initial value, use a `ThreadLocal<T>` factory.
- **Forgetting to dispose a `ThreadLocal<T>`**: its resources wait for the finalizer. Use `using`, or dispose it in the `Dispose` of the class that owns it (see [Chapter 26](../26-garbage-collection/README.md) for finalizers and the dispose pattern).
- **Reading `Values` without `trackAllValues`**: throws `InvalidOperationException`.
- **Keeping per-work-item data in a `ThreadLocal<T>` or `[ThreadStatic]` field on the thread pool without clearing it**: the next work item reads the previous one's value.
- **Passing data across `await` in a `ThreadLocal<T>` or `[ThreadStatic]` field**: after `await` the thread may change, and the value disappears or, worse, belongs to someone else. Use `AsyncLocal<T>`, or simply pass a parameter.
- **Expecting child work's changes to an `AsyncLocal<T>` to reach the caller**: values only flow down. Use a return value to bring results back.

### Sources and further reading

- [Microsoft Learn: Lazy initialization](https://learn.microsoft.com/dotnet/framework/performance/lazy-initialization) (the main source for this note)
- [Microsoft Learn: How to: Perform lazy initialization of objects](https://learn.microsoft.com/dotnet/framework/performance/how-to-perform-lazy-initialization-of-objects)
- [Microsoft Learn: `Lazy<T>` class](https://learn.microsoft.com/dotnet/api/system.lazy-1)
- [Microsoft Learn: LazyThreadSafetyMode enum](https://learn.microsoft.com/dotnet/api/system.threading.lazythreadsafetymode)
- [Microsoft Learn: LazyInitializer.EnsureInitialized method](https://learn.microsoft.com/dotnet/api/system.threading.lazyinitializer.ensureinitialized) (how each overload handles `null`, and that extra objects are not disposed)
- [Microsoft Learn: `ThreadLocal<T>` class](https://learn.microsoft.com/dotnet/api/system.threading.threadlocal-1)
- [Microsoft Learn: `ThreadLocal<T>`.Values property](https://learn.microsoft.com/dotnet/api/system.threading.threadlocal-1.values) (`trackAllValues`)
- [Microsoft Learn: `ThreadLocal<T>`.Dispose method](https://learn.microsoft.com/dotnet/api/system.threading.threadlocal-1.dispose)
- [Microsoft Learn: ThreadPool class](https://learn.microsoft.com/dotnet/api/system.threading.threadpool) (thread-local storage and `[ThreadStatic]` fields are not cleared when a thread is reused)
- [Microsoft Learn: ThreadStaticAttribute class](https://learn.microsoft.com/dotnet/api/system.threadstaticattribute)
- [Microsoft Learn: `AsyncLocal<T>` class](https://learn.microsoft.com/dotnet/api/system.threading.asynclocal-1)
- [Microsoft Learn: How to: Write a Parallel.For loop with thread-local variables](https://learn.microsoft.com/dotnet/standard/parallel-programming/how-to-write-a-parallel-for-loop-with-thread-local-variables)
- [Microsoft Learn: How to: Write a Parallel.ForEach loop with partition-local variables](https://learn.microsoft.com/dotnet/standard/parallel-programming/how-to-write-a-parallel-foreach-loop-with-partition-local-variables)

All links were opened and checked on 2026-12-20. Behavior the main source doesn't cover (`ThreadLocal<T>`'s `Dispose`, `trackAllValues`, thread-pool reuse, and how `LazyInitializer` handles `null`) comes from the API documentation listed above and was verified by running the example. The performance figures in this note come from this repository's [BenchmarkDotNet reports](../../benchmarks/32-lazy-benchmarks/README.md), which record the machine they were measured on.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/32-lazy-and-thread-local
dotnet run
```

The whole run takes about 1 to 2 seconds. Multithreaded results can differ from run to run.

---

[← Previous](../31-locking-in-dotnet/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../08-roslyn-sdk/33-roslyn-sdk/README.md)
