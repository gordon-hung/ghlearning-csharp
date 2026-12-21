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
