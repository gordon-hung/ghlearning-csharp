# 第 24 章：.NET 的鎖：lock、Lock 與 SemaphoreSlim

[English](README.md) ｜ 繁體中文

多條執行緒要改同一份資料時，得讓它們排隊一個一個來。C# 最常用的三種排隊方式是 `lock (object)`、.NET 9 起的 `System.Threading.Lock`，以及 `SemaphoreSlim`。前兩種是同步程式碼的鎖，`SemaphoreSlim` 則是在臨界區裡需要 `await` 時的選擇。

前置知識：[第 16 章 async/await](../../06-asynchronous-programming/16-async-await/README.zh-TW.md)、[第 23 章：Dictionary 與 ConcurrentDictionary](../23-dictionary-vs-concurrent-dictionary/README.zh-TW.md)。

### 重點摘要

- `lock (object)`：編譯成 `Monitor.Enter`／`Monitor.Exit` 包在 `try`／`finally` 裡；綁定執行緒、可重入；區塊裡不能 `await`（CS1996）
- `System.Threading.Lock`（.NET 9／C# 13）：`lock` 的對象是 `Lock` 型別時改用 `EnterScope()`，比 `Monitor` 輕量、意圖清楚；同樣綁定執行緒、不能 `await`；轉成 `object` 再 `lock` 會退回 `Monitor`（CS9216 警告）
- `SemaphoreSlim`：一個計數器；`SemaphoreSlim(1, 1)` 當成可以 `await` 的鎖，`SemaphoreSlim(N)` 限制同時 N 個；不綁定執行緒、不可重入，`Release` 一定要寫在 `finally`
- 怎麼選，以及為什麼不要 `lock (this)`、`lock (typeof(...))`、`lock` 字串

### 觀念講解

**比喻：** 臨界區（critical section）是一間只能一個人用的廁所。`lock` 是門上的鎖：鎖門的人才能開門（綁定執行緒），而且他在裡面可以再「鎖一次」不會把自己關在外面（可重入）。`SemaphoreSlim` 則是門口的號碼牌機，機器上寫著「剩幾張」：拿到牌就能進去，出來時把牌插回去，誰插回去都可以（不綁定執行緒）；但同一個人拿了一張還想再拿一張，只能在門口等自己出來，永遠等不到（不可重入）。`SemaphoreSlim(3)` 就是一次放三個人進去的號碼牌機。

#### lock (object)：編譯成 Monitor

`lock (gate) { … }` 只是語法糖，編譯器會把它展開成：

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

- **用 `try`／`finally` 包起來**：區塊裡丟出例外也一定會釋放鎖，不會讓別人永遠等下去。
- **綁定執行緒**：只有拿到鎖的那條執行緒能釋放它。別的執行緒呼叫 `Monitor.Exit` 會丟出 `SynchronizationLockException`。
- **可重入**：已經拿到鎖的執行緒再 `lock` 同一個物件不會卡住，`Monitor` 會記錄進入了幾次，離開同樣次數才真正釋放。
- **區塊裡不能 `await`**：`await` 之後的程式可能在另一條執行緒繼續執行，那條執行緒並不持有鎖，也就無法釋放。所以編譯器直接禁止：

```csharp
object gate = new();
lock (gate)
{
    await Task.Delay(100);   // CS1996：無法在 lock 陳述式的主體中等候
}
```

- 任何參考型別的物件都能拿來 `lock`，習慣上用一個專用的 `private readonly object _gate = new();`。

#### System.Threading.Lock（.NET 9／C# 13）

.NET 9 新增了專門用來當鎖的型別 `System.Threading.Lock`。C# 13 起，`lock` 的對象如果是 `Lock` 型別，編譯器不再呼叫 `Monitor`，而是改用 `EnterScope()`：

```csharp
using (newGate.EnterScope())                  // lock (newGate) 展開後就是這樣
{
    scopeCounter++;
}
```

- **比 `Monitor` 輕量**：`Monitor` 可以鎖任何物件，所以要靠物件標頭和額外的同步區塊（sync block）記錄鎖的狀態；`Lock` 是專用的型別，狀態直接存在自己身上。實際速度差多少要看情況：下方 BenchmarkDotNet 的量測中，沒有競爭時 `Lock` 快約 10%，4 條執行緒激烈競爭時則差不多，而且每次量測落差很大。最大的好處其實是下一點。
- **意圖清楚**：看到欄位型別是 `Lock`，就知道它只用來當鎖；也不會有人不小心拿它去做別的事。
- **和 `Monitor` 一樣綁定執行緒、可重入**：別的執行緒呼叫 `Exit` 也會丟出 `SynchronizationLockException`；`IsHeldByCurrentThread` 可以查目前執行緒有沒有持有它。
- **一樣不能 `await`**：`lock (newGate)` 裡寫 `await` 同樣是 CS1996；自己寫 `using (newGate.EnterScope())` 再 `await` 也不行，因為 `Lock.Scope` 是 `ref struct`，不能跨越 `await`（CS4007）。
- **轉成 `object` 就退回 `Monitor`**：只有靜態型別是 `Lock` 時編譯器才會用 `EnterScope()`。把它存進 `object` 變數或傳給接收 `object` 的方法後再 `lock`，用的就是 `Monitor`，`Lock` 本身根本沒被鎖住，和其他用 `lock (newGate)` 的程式碼也就互不排斥。編譯器會用 CS9216 警告：

```csharp
object boxed = newGate;   // CS9216 警告：Lock 轉換為其他型別，lock 可能會使用 Monitor
lock (boxed) { }
```

#### SemaphoreSlim：計數器

`SemaphoreSlim` 內部是一個計數：`Wait`／`WaitAsync` 把計數減 1（已經是 0 就等待），`Release` 加 1。

- **`SemaphoreSlim(1, 1)`：可以 `await` 的鎖**。初始值 1、最大值 1，同時只放一個進去。它有 `WaitAsync()`，等待時不會佔住執行緒，臨界區裡也可以 `await`：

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

- **`SemaphoreSlim(N)`：限制同時 N 個**。例如最多同時 3 個下載、最多同時 10 個資料庫連線，這種用法叫節流（throttling）。
- **不綁定執行緒**：它只認計數，不認是誰拿的。在一條執行緒 `Wait`、另一條 `Release` 完全合法，所以 `await` 之後換了執行緒也沒問題。
- **不可重入**：同一段程式已經拿到唯一的那個計數，再 `Wait` 一次就會等自己釋放，永遠卡住（自己把自己鎖死）。呼叫的方法裡如果又去 `WaitAsync` 同一個 `SemaphoreSlim`，就會發生這種事。
- **`Release` 一定要寫在 `finally`**：它不像 `lock` 有編譯器幫你包 `try`／`finally`。中間丟出例外而沒有 `Release`，計數就少了一個，之後所有人都進不去。
- `Release` 多呼叫一次會讓計數超過最大值，丟出 `SemaphoreFullException`；沒有設最大值（`new SemaphoreSlim(3)`）時則不會檢查，等於默默多放人進去。

#### 不要鎖公開看得到的物件

鎖的對象應該只有自己看得到。下面這些對象，外面的程式碼也拿得到，別人一鎖就會擋住你，甚至互相等待而死結：

- **`lock (this)`**：呼叫端手上就有這個物件，它也可以 `lock (account)`。
- **`lock (typeof(MyClass))`**：`Type` 物件整個程式共用，任何地方都能鎖它。
- **`lock ("某個字串")`**：字串常值會被 intern，兩段毫不相干的程式碼寫了相同的字串，拿到的其實是同一個物件。

改成私有、唯讀、專用的欄位：.NET 9 以上用 `private readonly Lock _gate = new();`，更早的版本用 `private readonly object _gate = new();`。

#### 用 BenchmarkDotNet 量測的結果

下面的數字出自 [`benchmarks/24-locking-benchmarks`](../../benchmarks/24-locking-benchmarks/README.zh-TW.md) 用 BenchmarkDotNet 在 Release 組態、.NET 11 上量測的報告：[沒有競爭](../../benchmarks/24-locking-benchmarks/results/UncontendedBenchmarks-report-github.md)、[4 條執行緒競爭](../../benchmarks/24-locking-benchmarks/results/ContendedBenchmarks-report-github.md)。每格是進出臨界區一次的平均時間，括號裡是相對於 `lock (object)` 的倍數；量測用的機器與 .NET 版本記錄在報告開頭。

| | `lock (object)` | `lock (Lock)` | `SemaphoreSlim.Wait` | `await SemaphoreSlim.WaitAsync()` |
| --- | --- | --- | --- | --- |
| 沒有競爭 | 16.27 ns | 14.58 ns（0.90 倍） | 34.23 ns（2.10 倍） | 46.77 ns（2.87 倍），每次配置 72 B |
| 4 條執行緒競爭 | 70.31 ns | 68.76 ns（0.98 倍） | 63.31 ns（0.90 倍） | 392.15 ns（5.58 倍），每次配置 83 B |

- 沒有競爭時，`Lock` 比 `lock (object)` 快約 10%。有競爭時兩者差不多；不過競爭時的數字每次量測落差很大，同一台機器先前在 .NET 10 上量到的結果是 `Lock` 慢了 1.66 倍。「輕量」不保證任何情況都比較快。
- 沒有競爭時，`SemaphoreSlim` 的成本大約是 `lock` 的 2 倍；`WaitAsync` 在競爭時特別貴，換來的是可以 `await`、等待時不佔住執行緒。
- 這些都是奈秒等級的差距。臨界區裡只要做一點實際的工作，鎖本身的成本就不重要了；選擇時優先看「臨界區裡有沒有 `await`」，而不是這張表。

#### 怎麼選

| 情況 | 選擇 |
| --- | --- |
| 短的、純同步的臨界區（沒有 `await`） | `lock`；.NET 9 以上配 `private readonly Lock _gate = new();`，否則用 `private readonly object _gate = new();` |
| 臨界區裡有 `await` | `SemaphoreSlim(1, 1)` 配 `WaitAsync` 和 `finally { Release(); }` |
| 限制同時進行的數量（節流） | `SemaphoreSlim(N)` |
| 只是讓一個數字安全地加減 | `Interlocked.Increment` 等，不需要鎖 |
| 一律不要 | `lock (this)`、`lock (typeof(...))`、`lock` 字串 |

`lock` 只保護同一個行程（process）裡的執行緒。多台伺服器或多個行程之間要互斥，需要資料庫、Redis 之類的分散式鎖，超出這一章的範圍。

### 範例程式

範例分成五段，用 8 條執行緒同時起跑，讓競態更容易出現。最後的 `#pragma warning disable CS9216` 是為了刻意示範「轉成 `object` 再 `lock`」，平常不該這樣寫。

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

某次執行的結果（數字每次都會不同）：

- **第 1 段**：沒加鎖只得到約 31 萬（預期 160 萬），`lock (object)` 和手寫的 `Monitor` 展開都是 1600000。巢狀 `lock` 同一個物件不會卡住；別的執行緒呼叫 `Monitor.Exit` 丟出 `SynchronizationLockException`。
- **第 2 段**：`lock (Lock)` 和手寫 `EnterScope()` 都是 1600000，可重入、綁定執行緒的行為和 `Monitor` 相同。轉成 `object` 再 `lock` 時 `Monitor.IsEntered` 是 `True`，`newGate.IsHeldByCurrentThread` 卻是 `False`。
- **第 3 段**：臨界區裡有 `await`、沒有保護時只得到約 1200（預期 8000），`SemaphoreSlim(1,1)` 是 8000。另一條執行緒 `Release` 成功；同一條執行緒再 `Wait` 等不到（`False`）；`Release` 沒放 `finally` 時，出錯後再也進不去。
- **第 4 段**：10 個下載同時進行的最大數量是 3，總共約 800 ms（分 4 批、每批 200 ms）。
- **第 5 段**：外部 `lock (bad)` 期間 `BadAccount.Deposit` 進不去，`GoodAccount` 用私有的 `Lock` 不受影響；兩處 `"帳戶"` 是同一個物件，一邊鎖住另一邊就進不去。

### 常見錯誤

- **為了在鎖裡 `await` 而改用 `Monitor.Enter`／`Exit`**：編譯器不擋了，但 `await` 之後換了執行緒，`Monitor.Exit` 就會丟出 `SynchronizationLockException`。臨界區有 `await` 就用 `SemaphoreSlim(1, 1)`。
- **`Release` 沒放在 `finally`**：一個例外就讓計數永久少一個。`WaitAsync` 之後立刻接 `try`，`Release` 放 `finally`。
- **在 `try` 裡面才 `WaitAsync`**：`WaitAsync` 失敗（例如被取消）時沒有拿到計數，`finally` 卻照樣 `Release`，計數反而多一個。`WaitAsync` 要寫在 `try` 之前。
- **以為 `SemaphoreSlim` 可以重入**：外層方法拿了鎖，又呼叫一個也會 `WaitAsync` 同一個 `SemaphoreSlim` 的方法，程式就停在那裡。把需要鎖的部分拆成「已經持有鎖」的私有方法。
- **把 `Lock` 存成 `object`、或宣告成 `object` 型別**：`lock` 會退回 `Monitor`，和其他 `lock (_gate)` 不互斥。欄位要宣告成 `Lock`，並留意 CS9216 警告。
- **在鎖裡做慢的事**：讀檔、連網路、呼叫不知道會做什麼的外部程式碼，都會讓其他執行緒白等，也容易造成死結。臨界區越短越好。
- **鎖 `this`、`typeof(...)` 或字串**：別人也拿得到。改用私有的專用欄位。

### 資料來源與延伸閱讀

- [Microsoft Learn：lock 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/lock)
- [Microsoft Learn：Monitor 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.monitor)
- [Microsoft Learn：System.Threading.Lock 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.lock)
- [Microsoft Learn：C# 13 的新功能（新的 Lock 物件）](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-13)
- [Microsoft Learn：lock 陳述式的錯誤與警告（CS9216 等）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/compiler-messages/lock-semantics)
- [Microsoft Learn：async 與 await 相關的錯誤與警告（CS1996 等）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/compiler-messages/async-await-errors)
- [Microsoft Learn：SemaphoreSlim 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.semaphoreslim)
- [Microsoft Learn：Semaphore 與 SemaphoreSlim](https://learn.microsoft.com/zh-tw/dotnet/standard/threading/semaphore-and-semaphoreslim)
- [Microsoft Learn：同步處理基本類型概觀](https://learn.microsoft.com/zh-tw/dotnet/standard/threading/overview-of-synchronization-primitives)
- [第 13 章：C# 13 的新 Lock 型別](../../03-whats-new/13-csharp-versions-11-to-15/README.zh-TW.md)

以上連結皆於 2026-12-20 實際開啟確認。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/24-locking-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 08-advanced-topics/24-locking-in-dotnet
dotnet run
```

整段大約需要 3～5 秒。多執行緒的結果每次執行都可能不同。

---

[← 上一章](../23-dictionary-vs-concurrent-dictionary/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../25-lazy-and-thread-local/README.zh-TW.md)
