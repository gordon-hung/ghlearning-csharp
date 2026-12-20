using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Diagnostics;

const int Threads = 8;

// ===== 1. 單執行緒：Dictionary 最快 =====
Console.WriteLine("== 1. 單執行緒：新增並讀取 100 萬筆 ==");
var sw = Stopwatch.StartNew();
var plain = new Dictionary<int, int>();
for (int i = 0; i < 1_000_000; i++) plain[i] = i;
long sum1 = 0;
for (int i = 0; i < 1_000_000; i++) sum1 += plain[i];
Console.WriteLine($"Dictionary：          {sw.ElapsedMilliseconds,5} ms");

sw.Restart();
var concurrent = new ConcurrentDictionary<int, int>();
for (int i = 0; i < 1_000_000; i++) concurrent[i] = i;
long sum2 = 0;
for (int i = 0; i < 1_000_000; i++) sum2 += concurrent[i];
Console.WriteLine($"ConcurrentDictionary：{sw.ElapsedMilliseconds,5} ms（多了鎖與額外配置，單執行緒下比較慢）");

// ===== 2. 多執行緒同時寫：Dictionary 會壞 =====
Console.WriteLine("\n== 2. 8 條執行緒同時對 10 個 key 各加 1，共 80 萬次 ==");
const int Increments = 100_000;
long expected = (long)Threads * Increments;

var unsafeCounts = new Dictionary<string, int>();
Exception? firstError = null;
var unsafeRun = Task.Run(() =>
{
    RunOnThreads(Threads, t =>
    {
        try
        {
            for (int i = 0; i < Increments; i++)
            {
                string key = $"k{i % 10}";
                unsafeCounts.TryGetValue(key, out int current);
                unsafeCounts[key] = current + 1;      // 沒有鎖：讀和寫之間別人也在改
            }
        }
        catch (Exception e)
        {
            Interlocked.CompareExchange(ref firstError, e, null);
        }
    });
});
if (!unsafeRun.Wait(TimeSpan.FromSeconds(10)))
{
    Console.WriteLine("Dictionary（沒加鎖）：10 秒內沒跑完，內部結構可能已經壞掉而卡住");
}
else if (firstError is not null)
{
    Console.WriteLine($"Dictionary（沒加鎖）：丟出例外 {firstError.GetType().Name}：{firstError.Message}");
}
else
{
    long total = 0;
    foreach (var pair in unsafeCounts) total += pair.Value;
    Console.WriteLine($"Dictionary（沒加鎖）：預期 {expected}，實際 {total}，key 數 {unsafeCounts.Count}");
}

var lockedCounts = new Dictionary<string, int>();
var gate = new Lock();
RunOnThreads(Threads, t =>
{
    for (int i = 0; i < Increments; i++)
    {
        string key = $"k{i % 10}";
        lock (gate)                                   // 自己包 lock：一次只有一條執行緒能進來
        {
            lockedCounts.TryGetValue(key, out int current);
            lockedCounts[key] = current + 1;
        }
    }
});
Console.WriteLine($"Dictionary + lock：    預期 {expected}，實際 {lockedCounts.Values.Sum()}");

var safeCounts = new ConcurrentDictionary<string, int>();
RunOnThreads(Threads, t =>
{
    for (int i = 0; i < Increments; i++)
    {
        safeCounts.AddOrUpdate($"k{i % 10}", 1, (_, old) => old + 1);   // 原子操作
    }
});
Console.WriteLine($"ConcurrentDictionary + AddOrUpdate：預期 {expected}，實際 {safeCounts.Values.Sum()}");

var notAtomic = new ConcurrentDictionary<string, int>();
RunOnThreads(Threads, t =>
{
    for (int i = 0; i < Increments; i++)
    {
        string key = $"k{i % 10}";
        notAtomic[key] = notAtomic.GetValueOrDefault(key) + 1;   // 讀、寫各自安全，但合起來不是原子
    }
});
Console.WriteLine($"ConcurrentDictionary + 讀了再寫：預期 {expected}，實際 {notAtomic.Values.Sum()}");

// ===== 3. 原子操作 =====
Console.WriteLine("\n== 3. 原子操作 ==");
var stock = new ConcurrentDictionary<string, int>();
Console.WriteLine($"TryAdd(\"蘋果\", 10)：{stock.TryAdd("蘋果", 10)}");
Console.WriteLine($"再 TryAdd(\"蘋果\", 99)：{stock.TryAdd("蘋果", 99)}（已存在，不會覆蓋）");
Console.WriteLine($"TryUpdate(\"蘋果\", 7, 比較值 10)：{stock.TryUpdate("蘋果", 7, 10)}（目前是 10 才改成 7）");
Console.WriteLine($"TryUpdate(\"蘋果\", 5, 比較值 10)：{stock.TryUpdate("蘋果", 5, 10)}（目前已經不是 10）");
Console.WriteLine($"GetOrAdd(\"香蕉\", 3)：{stock.GetOrAdd("香蕉", 3)}");
Console.WriteLine($"AddOrUpdate(\"香蕉\", 1, 加 2)：{stock.AddOrUpdate("香蕉", 1, (_, old) => old + 2)}");
Console.WriteLine($"TryRemove(\"蘋果\")：{stock.TryRemove("蘋果", out int removed)}，拿到 {removed}");

// ===== 4. 先檢查再動作的競態，以及 GetOrAdd 與 Lazy<T> =====
Console.WriteLine("\n== 4. 8 條執行緒同時要同一個 key 的「昂貴物件」 ==");
int created = 0;
string CreateExpensive()
{
    Interlocked.Increment(ref created);
    Thread.Sleep(100);                                // 模擬很花時間的建立工作
    return $"物件#{Guid.NewGuid().ToString()[..4]}";
}

var checkThenAct = new ConcurrentDictionary<string, string>();
var seen1 = new ConcurrentBag<string>();
RunOnThreads(Threads, t =>
{
    if (!checkThenAct.ContainsKey("config"))          // 先檢查……
        checkThenAct["config"] = CreateExpensive();   // ……再動作：兩步之間別人也通過了檢查
    seen1.Add(checkThenAct["config"]);
});
Console.WriteLine($"ContainsKey 再指定：建立 {created} 次，各執行緒拿到 {seen1.Distinct().Count()} 種不同的物件");

created = 0;
var getOrAdd = new ConcurrentDictionary<string, string>();
var seen2 = new ConcurrentBag<string>();
RunOnThreads(Threads, t => seen2.Add(getOrAdd.GetOrAdd("config", _ => CreateExpensive())));
Console.WriteLine($"GetOrAdd(factory)：  建立 {created} 次，各執行緒拿到 {seen2.Distinct().Count()} 種不同的物件");

created = 0;
var lazy = new ConcurrentDictionary<string, Lazy<string>>();
var seen3 = new ConcurrentBag<string>();
RunOnThreads(Threads, t => seen3.Add(lazy.GetOrAdd("config", _ => new Lazy<string>(CreateExpensive)).Value));
Console.WriteLine($"GetOrAdd + Lazy<T>：  建立 {created} 次，各執行緒拿到 {seen3.Distinct().Count()} 種不同的物件");

// ===== 5. 列舉：Dictionary 會丟例外，ConcurrentDictionary 不會但不是快照 =====
Console.WriteLine("\n== 5. 一邊列舉一邊新增 ==");
var d = new Dictionary<int, string> { [1] = "a", [2] = "b", [3] = "c" };
try
{
    foreach (var pair in d)
        d[pair.Key + 100] = "new";
}
catch (InvalidOperationException e)
{
    Console.WriteLine($"Dictionary：{e.GetType().Name}：{e.Message}");
}

var cd = new ConcurrentDictionary<int, string> { [1] = "a", [2] = "b", [3] = "c" };
int visited = 0;
foreach (var pair in cd)
{
    visited++;
    if (pair.Key < 100) cd[pair.Key + 100] = "new";
}
Console.WriteLine($"ConcurrentDictionary：沒有例外；列舉開始時 3 筆，列舉中看到 {visited} 筆，結束後共 {cd.Count} 筆（不是快照）");
var snapshot = cd.ToArray();                          // 需要固定的快照就用 ToArray（會鎖住全部分段）
Console.WriteLine($"ToArray 快照：{snapshot.Length} 筆");

// ===== 6. Count 很貴：會鎖住所有分段 =====
Console.WriteLine("\n== 6. 呼叫 Count 10 萬次 ==");
var big = new ConcurrentDictionary<int, int>();
for (int i = 0; i < 1_000; i++) big[i] = i;
var small = new Dictionary<int, int>(big);
sw.Restart();
long c1 = 0;
for (int i = 0; i < 100_000; i++) c1 += small.Count;
long dictMs = sw.ElapsedMilliseconds;
sw.Restart();
long c2 = 0;
for (int i = 0; i < 100_000; i++) c2 += big.Count;
Console.WriteLine($"Dictionary.Count：{dictMs} ms；ConcurrentDictionary.Count：{sw.ElapsedMilliseconds} ms");

// ===== 7. 建好後只讀：FrozenDictionary =====
Console.WriteLine("\n== 7. 建好後只讀：FrozenDictionary ==");
FrozenDictionary<string, string> countries = new Dictionary<string, string>
{
    ["TW"] = "台灣",
    ["JP"] = "日本",
    ["US"] = "美國"
}.ToFrozenDictionary();                              // 建立時多花一點時間，換取之後更快的讀取
var lookups = new ConcurrentBag<string>();
RunOnThreads(Threads, t => lookups.Add(countries[t % 2 == 0 ? "TW" : "JP"]));
Console.WriteLine($"8 條執行緒同時讀取：{string.Join("、", lookups.Distinct().Order())}，不需要任何鎖");

// ===== 8. 跨多個 key 的一致性：要自己 lock =====
Console.WriteLine("\n== 8. 兩個帳戶互相轉帳，總額應該永遠是 1000 ==");
var accounts = new ConcurrentDictionary<string, int> { ["A"] = 500, ["B"] = 500 };
int badReads = CountInconsistentTotals(accounts, useLock: false);
Console.WriteLine($"ConcurrentDictionary（每個操作原子，但沒有跨 key 鎖）：讀到總額不是 1000 的次數 {badReads}");
accounts = new ConcurrentDictionary<string, int> { ["A"] = 500, ["B"] = 500 };
badReads = CountInconsistentTotals(accounts, useLock: true);
Console.WriteLine($"轉帳與讀取都包在同一個 lock 裡：讀到總額不是 1000 的次數 {badReads}");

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

int CountInconsistentTotals(ConcurrentDictionary<string, int> acc, bool useLock)
{
    var transferLock = new Lock();
    int bad = 0;
    bool done = false;
    var reader = new Thread(() =>
    {
        while (!Volatile.Read(ref done))
        {
            int total;
            if (useLock)
                lock (transferLock) { total = acc["A"] + acc["B"]; }
            else
                total = acc["A"] + acc["B"];
            if (total != 1000) Interlocked.Increment(ref bad);
        }
    });
    reader.Start();
    RunOnThreads(4, t =>
    {
        for (int i = 0; i < 200_000; i++)
        {
            string from = (i + t) % 2 == 0 ? "A" : "B";
            string to = from == "A" ? "B" : "A";
            if (useLock)
            {
                lock (transferLock)
                {
                    acc[from] -= 1;
                    acc[to] += 1;
                }
            }
            else
            {
                acc.AddOrUpdate(from, 0, (_, v) => v - 1);   // 單一操作是原子的……
                acc.AddOrUpdate(to, 0, (_, v) => v + 1);     // ……但兩步之間別人看得到「錢不見了」
            }
        }
    });
    Volatile.Write(ref done, true);
    reader.Join();
    return bad;
}
