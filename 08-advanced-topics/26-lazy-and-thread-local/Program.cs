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
