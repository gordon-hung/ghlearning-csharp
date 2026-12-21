# Chapter 24: Locking in .NET — lock vs System.Threading.Lock vs SemaphoreSlim

English ｜ [繁體中文](README.zh-TW.md)

When several threads change the same data, they have to take turns. The three most common ways to make them take turns in C# are `lock (object)`, `System.Threading.Lock` from .NET 9 on, and `SemaphoreSlim`. The first two are locks for synchronous code; `SemaphoreSlim` is what you reach for when the critical section needs to `await`.

Background: [Chapter 16 async/await](../../06-asynchronous-programming/16-async-await/README.md), [Chapter 23: Dictionary vs ConcurrentDictionary](../23-dictionary-vs-concurrent-dictionary/README.md).

### At a glance

- `lock (object)`: compiled into `Monitor.Enter`/`Monitor.Exit` wrapped in `try`/`finally`; thread-affine and reentrant; no `await` inside the block (CS1996)
- `System.Threading.Lock` (.NET 9 / C# 13): when the target of `lock` is a `Lock`, the compiler uses `EnterScope()` instead, which is lighter than `Monitor` and states the intent clearly; also thread-affine, also no `await`; cast it to `object` and `lock` falls back to `Monitor` (warning CS9216)
- `SemaphoreSlim`: a counter; `SemaphoreSlim(1, 1)` works as a lock you can `await`, `SemaphoreSlim(N)` allows N at a time; not thread-affine and not reentrant, and `Release` always goes in `finally`
- How to choose, and why not to `lock (this)`, `lock (typeof(...))` or lock on a string

### Concepts

**Analogy:** a critical section is a single-occupancy restroom. `lock` is the lock on its door: only the person who locked it can unlock it (thread-affine), and while inside they can "lock it again" without locking themselves out (reentrant). `SemaphoreSlim` is a ticket machine at the door showing how many tickets are left: take a ticket and you may enter, put it back on the way out, and anyone may put a ticket back (not thread-affine). But if the same person, already holding the only ticket, wants a second one, they wait at the door for themselves to come out, which never happens (not reentrant). `SemaphoreSlim(3)` is a machine that lets three people in at a time.

#### lock (object): compiled into Monitor

`lock (gate) { … }` is syntactic sugar; the compiler expands it into:

```csharp
bool lockTaken = false;                       // 編譯器把 lock (gate) { … } 展開成這個樣子
try
{
    Monitor.Enter(gate, ref lockTaken);
    expandedCounter++;
}
finally
{
    if (lockTaken) Monitor.Exit(gate);
}
```

- **Wrapped in `try`/`finally`**: the lock is released even if the block throws, so nobody waits forever.
- **Thread-affine**: only the thread that took the lock can release it. Another thread calling `Monitor.Exit` gets a `SynchronizationLockException`.
- **Reentrant**: a thread that already holds the lock can `lock` the same object again without blocking; `Monitor` counts the entries and releases only after the same number of exits.
- **No `await` inside the block**: code after an `await` may resume on a different thread, which doesn't hold the lock and so couldn't release it. The compiler simply forbids it:

```csharp
object gate = new();
lock (gate)
{
    await Task.Delay(100);   // CS1996：無法在 lock 陳述式的主體中等候
}
```

- Any reference-type object can be locked; by convention you use a dedicated `private readonly object _gate = new();`.

#### System.Threading.Lock (.NET 9 / C# 13)

.NET 9 added `System.Threading.Lock`, a type made only for locking. From C# 13 on, when the target of `lock` is a `Lock`, the compiler no longer calls `Monitor` and uses `EnterScope()` instead:

```csharp
using (newGate.EnterScope())                  // lock (newGate) 展開後就是這樣
{
    scopeCounter++;
}
```

- **Lighter than `Monitor`**: `Monitor` can lock any object, so it keeps the lock state in the object header and an extra sync block; `Lock` is a dedicated type that keeps its state in itself. How much faster it is depends on the situation: in the BenchmarkDotNet measurements below, `Lock` is about 10% faster without contention, and about even with 4 threads contending heavily, where results also vary a lot between runs. The bigger benefit is the next point.
- **Clear intent**: a field typed `Lock` is obviously only a lock, and nobody will accidentally use it for anything else.
- **Thread-affine and reentrant, like `Monitor`**: another thread calling `Exit` also gets a `SynchronizationLockException`; `IsHeldByCurrentThread` tells you whether the current thread holds it.
- **Still no `await`**: `await` inside `lock (newGate)` is also CS1996; writing `using (newGate.EnterScope())` by hand and awaiting inside doesn't work either, because `Lock.Scope` is a `ref struct` that can't live across an `await` (CS4007).
- **Cast to `object` and it falls back to `Monitor`**: the compiler uses `EnterScope()` only when the static type is `Lock`. Store it in an `object` variable, or pass it to a method that takes `object`, and `lock` uses `Monitor`: the `Lock` itself isn't locked at all, and that code no longer excludes code that uses `lock (newGate)`. The compiler warns with CS9216:

```csharp
object boxed = newGate;   // CS9216 警告：Lock 轉換為其他型別，lock 可能會使用 Monitor
lock (boxed) { }
```

#### SemaphoreSlim: a counter

Inside a `SemaphoreSlim` is a count: `Wait`/`WaitAsync` decrements it (and waits if it is already 0), `Release` increments it.

- **`SemaphoreSlim(1, 1)`: a lock you can `await`**. Initial count 1, maximum 1, so only one caller is inside at a time. It has `WaitAsync()`, which doesn't tie up a thread while waiting, and the critical section can `await`:

```csharp
await mutex.WaitAsync();
try
{
    int value = asyncSafe;
    await Task.Yield();                       // lock 區塊裡不能 await，SemaphoreSlim 可以
    asyncSafe = value + 1;
}
finally
{
    mutex.Release();                          // 一定要放在 finally
}
```

- **`SemaphoreSlim(N)`: at most N at a time**. For example, at most 3 downloads or at most 10 database connections at once; this is called throttling.
- **Not thread-affine**: it only knows the count, not who took it. Calling `Wait` on one thread and `Release` on another is perfectly legal, so resuming on another thread after an `await` is fine.
- **Not reentrant**: if your code already holds the only count and calls `Wait` again, it waits for itself to release and blocks forever (it deadlocks on itself). This happens when a method you call also calls `WaitAsync` on the same `SemaphoreSlim`.
- **`Release` always goes in `finally`**: unlike `lock`, there is no compiler-generated `try`/`finally`. If an exception skips `Release`, the count is one short and from then on nobody gets in.
- Calling `Release` one time too many pushes the count above its maximum and throws `SemaphoreFullException`; without a maximum (`new SemaphoreSlim(3)`) there is no check, which silently lets one more caller in.

#### Don't lock on objects others can see

What you lock on should be visible only to you. Outside code can get hold of the targets below, so if someone else locks them they block you, or you both wait for each other and deadlock:

- **`lock (this)`**: the caller holds the same object and can `lock (account)` too.
- **`lock (typeof(MyClass))`**: the `Type` object is shared by the whole program, and anything can lock it.
- **`lock ("some string")`**: string literals are interned, so two unrelated pieces of code that use the same literal get the very same object.

Use a private, read-only, dedicated field instead: `private readonly Lock _gate = new();` on .NET 9 and later, `private readonly object _gate = new();` on earlier versions.

#### Measured with BenchmarkDotNet

The numbers below come from the BenchmarkDotNet reports produced by [`benchmarks/24-locking-benchmarks`](../../benchmarks/24-locking-benchmarks/README.md) in the Release configuration on .NET 11: [uncontended](../../benchmarks/24-locking-benchmarks/results/UncontendedBenchmarks-report-github.md) and [4 threads contending](../../benchmarks/24-locking-benchmarks/results/ContendedBenchmarks-report-github.md). Each cell is the average time to enter and leave the critical section once, with the ratio to `lock (object)` in parentheses; the machine and .NET version are recorded at the top of each report.

| | `lock (object)` | `lock (Lock)` | `SemaphoreSlim.Wait` | `await SemaphoreSlim.WaitAsync()` |
| --- | --- | --- | --- | --- |
| Uncontended | 16.27 ns | 14.58 ns (0.90×) | 34.23 ns (2.10×) | 46.77 ns (2.87×), 72 B allocated per call |
| 4 threads contending | 70.31 ns | 68.76 ns (0.98×) | 63.31 ns (0.90×) | 392.15 ns (5.58×), 83 B allocated per call |

- Without contention `Lock` is about 10% faster than `lock (object)`. Under contention the two are about even, but contended numbers vary a lot between runs: an earlier run on the same machine with .NET 10 had `Lock` 1.66 times slower. "Lighter" doesn't guarantee faster in every situation.
- Without contention `SemaphoreSlim` costs about twice as much as `lock`; `WaitAsync` is especially expensive under contention, and what you get for it is the ability to `await` and not tying up a thread while waiting.
- These differences are all in nanoseconds. As soon as the critical section does any real work, the cost of the lock itself stops mattering; choose based on whether the critical section contains `await`, not on this table.

#### How to choose

| Situation | Choice |
| --- | --- |
| A short, purely synchronous critical section (no `await`) | `lock`; with `private readonly Lock _gate = new();` on .NET 9 and later, otherwise `private readonly object _gate = new();` |
| The critical section contains `await` | `SemaphoreSlim(1, 1)` with `WaitAsync` and `finally { Release(); }` |
| Limiting how many run at once (throttling) | `SemaphoreSlim(N)` |
| Just adding to or subtracting from a number safely | `Interlocked.Increment` and friends, no lock needed |
| Never | `lock (this)`, `lock (typeof(...))`, locking on a string |

`lock` only protects threads inside one process. Mutual exclusion across servers or processes needs a distributed lock built on a database, Redis and the like, which is beyond this note.

### Example code

The example has five parts and starts 8 threads at the same moment so races show up more easily. The `#pragma warning disable CS9216` near the end is there to demonstrate "cast to `object`, then `lock`" on purpose; don't write that in real code.

```csharp
using System.Diagnostics;

const int Threads = 8;
const int Increments = 200_000;
long expected = (long)Threads * Increments;

// ===== 1. lock (object)：編譯成 Monitor.Enter/Exit =====
Console.WriteLine("== 1. lock (object)：編譯成 Monitor.Enter/Exit 包 try/finally ==");
int unsafeCounter = 0;
RunOnThreads(Threads, _ =>
{
    for (int i = 0; i < Increments; i++) unsafeCounter++;   // 沒有鎖：讀、加、寫之間會被插隊
});
Console.WriteLine($"沒加鎖：            預期 {expected}，實際 {unsafeCounter}");

object gate = new();
int monitorCounter = 0;
RunOnThreads(Threads, _ =>
{
    for (int i = 0; i < Increments; i++)
    {
        lock (gate) { monitorCounter++; }
    }
});
Console.WriteLine($"lock (object)：     預期 {expected}，實際 {monitorCounter}");

int expandedCounter = 0;
RunOnThreads(Threads, _ =>
{
    for (int i = 0; i < Increments; i++)
    {
        bool lockTaken = false;                       // 編譯器把 lock (gate) { … } 展開成這個樣子
        try
        {
            Monitor.Enter(gate, ref lockTaken);
            expandedCounter++;
        }
        finally
        {
            if (lockTaken) Monitor.Exit(gate);
        }
    }
});
Console.WriteLine($"手寫 Monitor 展開：  預期 {expected}，實際 {expandedCounter}");

lock (gate)
{
    lock (gate)                                       // 同一條執行緒再進入一次：可重入，不會卡住
    {
        Console.WriteLine($"巢狀 lock 同一個物件：可重入，Monitor.IsEntered = {Monitor.IsEntered(gate)}");
    }
}

Monitor.Enter(gate);
try
{
    Console.WriteLine($"綁定執行緒：別的執行緒呼叫 Monitor.Exit → {ExitFromOtherThread(() => Monitor.Exit(gate))}");
}
finally
{
    Monitor.Exit(gate);
}

// ===== 2. System.Threading.Lock（.NET 9 / C# 13）=====
Console.WriteLine("\n== 2. System.Threading.Lock ==");
var newGate = new Lock();
int lockCounter = 0;
RunOnThreads(Threads, _ =>
{
    for (int i = 0; i < Increments; i++)
    {
        lock (newGate) { lockCounter++; }             // 型別是 Lock，編譯器改用 EnterScope()
    }
});
Console.WriteLine($"lock (Lock)：       預期 {expected}，實際 {lockCounter}");

int scopeCounter = 0;
RunOnThreads(Threads, _ =>
{
    for (int i = 0; i < Increments; i++)
    {
        using (newGate.EnterScope())                  // lock (newGate) 展開後就是這樣
        {
            scopeCounter++;
        }
    }
});
Console.WriteLine($"手寫 EnterScope()：  預期 {expected}，實際 {scopeCounter}");

lock (newGate)
{
    lock (newGate)
    {
        Console.WriteLine($"巢狀 lock 同一個 Lock：可重入，IsHeldByCurrentThread = {newGate.IsHeldByCurrentThread}");
    }
}

newGate.Enter();
try
{
    Console.WriteLine($"綁定執行緒：別的執行緒呼叫 Lock.Exit → {ExitFromOtherThread(newGate.Exit)}");
}
finally
{
    newGate.Exit();
}

#pragma warning disable CS9216                          // 刻意示範：把 Lock 當成 object 用
object boxed = newGate;
lock (boxed)                                          // 退回 Monitor，Lock 本身完全沒被鎖住
{
    Console.WriteLine($"轉成 object 再 lock：Monitor.IsEntered = {Monitor.IsEntered(boxed)}，newGate.IsHeldByCurrentThread = {newGate.IsHeldByCurrentThread}");
}
#pragma warning restore CS9216

// ===== 3. SemaphoreSlim(1, 1)：可以 await 的鎖 =====
Console.WriteLine("\n== 3. SemaphoreSlim(1, 1)：臨界區裡有 await ==");
const int AsyncIncrements = 1_000;
long asyncExpected = (long)Threads * AsyncIncrements;

int asyncUnsafe = 0;
await Task.WhenAll(Enumerable.Range(0, Threads).Select(_ => Task.Run(async () =>
{
    for (int i = 0; i < AsyncIncrements; i++)
    {
        int value = asyncUnsafe;
        await Task.Yield();                           // 讀和寫之間有 await，別的工作可以插進來
        asyncUnsafe = value + 1;
    }
})));
Console.WriteLine($"沒有保護：          預期 {asyncExpected}，實際 {asyncUnsafe}");

var mutex = new SemaphoreSlim(1, 1);
int asyncSafe = 0;
await Task.WhenAll(Enumerable.Range(0, Threads).Select(_ => Task.Run(async () =>
{
    for (int i = 0; i < AsyncIncrements; i++)
    {
        await mutex.WaitAsync();
        try
        {
            int value = asyncSafe;
            await Task.Yield();                       // lock 區塊裡不能 await，SemaphoreSlim 可以
            asyncSafe = value + 1;
        }
        finally
        {
            mutex.Release();                          // 一定要放在 finally
        }
    }
})));
Console.WriteLine($"SemaphoreSlim(1,1)：預期 {asyncExpected}，實際 {asyncSafe}");

mutex.Wait();
var releaser = new Thread(() => mutex.Release());     // 不綁定執行緒：別的執行緒也能 Release
releaser.Start();
releaser.Join();
Console.WriteLine($"不綁定執行緒：主執行緒 Wait、另一條執行緒 Release，之後 CurrentCount = {mutex.CurrentCount}");

mutex.Wait();
bool again = mutex.Wait(TimeSpan.FromMilliseconds(300));
Console.WriteLine($"不可重入：同一條執行緒再 Wait 一次 → {again}（沒設逾時的話會永遠卡住）");
mutex.Release();

var leaky = new SemaphoreSlim(1, 1);
try
{
    await DoWorkWithoutFinallyAsync(leaky);
}
catch (InvalidOperationException)
{
}
Console.WriteLine($"Release 沒放 finally，出錯後再 WaitAsync(300 ms) → {await leaky.WaitAsync(300)}（計數漏還，之後誰都進不去）");

var careful = new SemaphoreSlim(1, 1);
try
{
    await DoWorkWithFinallyAsync(careful);
}
catch (InvalidOperationException)
{
}
Console.WriteLine($"Release 放在 finally，出錯後再 WaitAsync(300 ms) → {await careful.WaitAsync(300)}");

// ===== 4. SemaphoreSlim(N)：限制同時 N 個 =====
Console.WriteLine("\n== 4. SemaphoreSlim(3)：10 個下載，最多同時 3 個 ==");
var throttle = new SemaphoreSlim(3);
int running = 0;
int maxRunning = 0;
var sw = Stopwatch.StartNew();
await Task.WhenAll(Enumerable.Range(1, 10).Select(async id =>
{
    await throttle.WaitAsync();
    try
    {
        int now = Interlocked.Increment(ref running);
        InterlockedMax(ref maxRunning, now);
        await Task.Delay(200);                        // 模擬下載
        Interlocked.Decrement(ref running);
    }
    finally
    {
        throttle.Release();
    }
}));
Console.WriteLine($"同時進行的最大數量：{maxRunning}，總共花了約 {sw.ElapsedMilliseconds} ms（10 個分 4 批，每批 200 ms）");

// ===== 5. 不要鎖公開看得到的物件 =====
Console.WriteLine("\n== 5. 不要 lock (this)、lock 字串 ==");
var bad = new BadAccount();
lock (bad)                                            // 外部程式碼剛好也拿帳戶物件來鎖
{
    var depositor = new Thread(() => bad.Deposit(100));
    depositor.Start();
    Console.WriteLine($"外部 lock (bad) 期間，BadAccount.Deposit 300 ms 內完成了嗎？{depositor.Join(300)}");
}

var good = new GoodAccount();
lock (good)
{
    var depositor = new Thread(() => good.Deposit(100));
    depositor.Start();
    Console.WriteLine($"外部 lock (good) 期間，GoodAccount.Deposit 300 ms 內完成了嗎？{depositor.Join(300)}");
}

string keyInA = "帳戶";
string keyInB = "帳戶";                               // 字串常值會被 intern：兩處其實是同一個物件
lock (keyInA)
{
    var other = new Thread(() => { lock (keyInB) { } });
    other.Start();
    Console.WriteLine($"兩處 \"帳戶\" 是同一個物件嗎？{ReferenceEquals(keyInA, keyInB)}；另一段程式 lock (\"帳戶\") 300 ms 內進得去嗎？{other.Join(300)}");
}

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

string ExitFromOtherThread(Action exit)
{
    string result = "沒有例外";
    var other = new Thread(() =>
    {
        try { exit(); }
        catch (SynchronizationLockException e) { result = $"{e.GetType().Name}（不是持有者，不能釋放）"; }
    });
    other.Start();
    other.Join();
    return result;
}

async Task DoWorkWithoutFinallyAsync(SemaphoreSlim semaphore)
{
    await semaphore.WaitAsync();
    Fail();                                           // 這裡丟出例外……
    semaphore.Release();                              // ……這行就永遠不會執行
}

async Task DoWorkWithFinallyAsync(SemaphoreSlim semaphore)
{
    await semaphore.WaitAsync();
    try
    {
        Fail();
    }
    finally
    {
        semaphore.Release();
    }
}

void Fail() => throw new InvalidOperationException("處理時出錯");

void InterlockedMax(ref int target, int value)
{
    int current;
    while (value > (current = Volatile.Read(ref target)) &&
           Interlocked.CompareExchange(ref target, value, current) != current)
    {
    }
}

class BadAccount
{
    public int Balance { get; private set; }

    public void Deposit(int amount)
    {
        lock (this)                                   // this 誰都拿得到，外面的人也能鎖它
        {
            Balance += amount;
        }
    }
}

class GoodAccount
{
    private readonly Lock _gate = new();              // 私有的鎖，只有自己用得到
    public int Balance { get; private set; }

    public void Deposit(int amount)
    {
        lock (_gate)
        {
            Balance += amount;
        }
    }
}
```

Results from one run (numbers change every run):

- **Part 1**: without a lock the count ends around 310,000 (1.6 million expected); `lock (object)` and the hand-written `Monitor` expansion both reach 1600000. Nested `lock` on the same object doesn't block; another thread calling `Monitor.Exit` gets `SynchronizationLockException`.
- **Part 2**: `lock (Lock)` and a hand-written `EnterScope()` both reach 1600000, and reentrancy and thread affinity behave like `Monitor`. After the cast to `object`, `Monitor.IsEntered` is `True` while `newGate.IsHeldByCurrentThread` is `False`.
- **Part 3**: with an `await` inside an unprotected critical section the count ends around 1,200 (8000 expected); `SemaphoreSlim(1,1)` gives 8000. Releasing from another thread works; a second `Wait` on the same thread never gets in (`False`); with `Release` outside `finally`, nobody gets in after the error.
- **Part 4**: at most 3 of the 10 downloads run at once, about 800 ms in total (4 batches of 200 ms).
- **Part 5**: while outside code holds `lock (bad)`, `BadAccount.Deposit` can't get in; `GoodAccount`, with its private `Lock`, isn't affected. The two `"帳戶"` literals are the same object, so while one side holds it the other can't get in.

### Common mistakes

- **Switching to `Monitor.Enter`/`Exit` to `await` inside a lock**: the compiler no longer complains, but once the `await` resumes on another thread, `Monitor.Exit` throws `SynchronizationLockException`. If the critical section awaits, use `SemaphoreSlim(1, 1)`.
- **`Release` not in `finally`**: one exception and the count is permanently one short. Put `try` right after `WaitAsync`, and `Release` in `finally`.
- **Calling `WaitAsync` inside the `try`**: if `WaitAsync` fails (it was cancelled, for example), no count was taken but `finally` releases anyway, so the count ends up one too high. `WaitAsync` goes before the `try`.
- **Assuming `SemaphoreSlim` is reentrant**: an outer method takes the lock and calls another method that also calls `WaitAsync` on the same `SemaphoreSlim`, and the program stops right there. Split the locked work into private methods that assume the lock is already held.
- **Storing a `Lock` as `object`, or declaring the field as `object`**: `lock` falls back to `Monitor` and no longer excludes other `lock (_gate)` code. Declare the field as `Lock` and pay attention to CS9216.
- **Doing slow work inside a lock**: reading files, network calls, or calling outside code you don't control all keep other threads waiting and invite deadlocks. Keep critical sections as short as possible.
- **Locking on `this`, `typeof(...)` or a string**: others can get hold of them. Use a private, dedicated field.

### Sources and further reading

- [Microsoft Learn: The lock statement](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/lock)
- [Microsoft Learn: Monitor class](https://learn.microsoft.com/dotnet/api/system.threading.monitor)
- [Microsoft Learn: System.Threading.Lock class](https://learn.microsoft.com/dotnet/api/system.threading.lock)
- [Microsoft Learn: What's new in C# 13 (the new Lock object)](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-13)
- [Microsoft Learn: Lock statement errors and warnings (CS9216 and others)](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-messages/lock-semantics)
- [Microsoft Learn: Errors and warnings involving async and await (CS1996 and others)](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-messages/async-await-errors)
- [Microsoft Learn: SemaphoreSlim class](https://learn.microsoft.com/dotnet/api/system.threading.semaphoreslim)
- [Microsoft Learn: Semaphore and SemaphoreSlim](https://learn.microsoft.com/dotnet/standard/threading/semaphore-and-semaphoreslim)
- [Microsoft Learn: Overview of synchronization primitives](https://learn.microsoft.com/dotnet/standard/threading/overview-of-synchronization-primitives)
- [Chapter 13: the new Lock type in C# 13](../../03-whats-new/13-csharp-versions-11-to-15/README.md)

All links were opened and checked on 2026-12-20. The performance figures in this note come from this repository's [BenchmarkDotNet reports](../../benchmarks/24-locking-benchmarks/README.md), which record the machine they were measured on.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 08-advanced-topics/24-locking-in-dotnet
dotnet run
```

The whole run takes about 3 to 5 seconds. Multithreaded results can differ on every run. Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../23-dictionary-vs-concurrent-dictionary/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../25-lazy-and-thread-local/README.md)
