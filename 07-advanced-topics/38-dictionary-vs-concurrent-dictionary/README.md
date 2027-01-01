# Chapter 38: Dictionary vs ConcurrentDictionary

English ｜ [繁體中文](README.zh-TW.md)

Both are dictionaries that look up a value by key. The difference is whether several threads can change them at the same time. Picking the wrong one costs you differently: `ConcurrentDictionary` on a single thread is just a bit slower, but `Dictionary` shared between threads can corrupt your data.

Background: [Chapter 24 Dictionary and LINQ](../../04-linq/24-dictionary-and-linq/README.md), [Chapter 26 async/await](../../05-asynchronous-programming/26-async-await/README.md).

### At a glance

- `Dictionary<TKey, TValue>`: no locks, fastest for writes on a single thread; safe for concurrent reads only, and can break as soon as anyone writes
- `ConcurrentDictionary<TKey, TValue>`: lock-free reads, writes protected by striped locks; atomic operations such as `TryAdd`, `TryRemove`, `TryUpdate`, `GetOrAdd` and `AddOrUpdate`
- The check-then-act race, and why a `GetOrAdd` factory can run more than once and when to store a `Lazy<T>`
- How enumeration, `Count`, `Keys`, `Values` and `ToArray` behave, and what they cost
- How to choose: `Dictionary`, `FrozenDictionary`, `ConcurrentDictionary`, and when you still need your own `lock`

### Concepts

**Analogy:** a `Dictionary` is a notebook with a single writer, which is as fast as it gets; if two people scribble on the same page at once, the words overlap and the page may even tear. A `ConcurrentDictionary` is a bank with several counters: looking things up needs no queue (reads take no lock), and deposits and withdrawals queue per counter (striped locks), so different counters can serve customers at the same time.

#### Dictionary: fastest writes on one thread, careful with many

- **It has no locks at all**, which is why it is the fastest for writes on a single thread; lookups are about as fast as with `ConcurrentDictionary` (see "Measured with BenchmarkDotNet" below).
- **Concurrent reads are safe**: as long as no thread modifies it, many threads can look things up at once.
- **A single writer is enough to break it**: adding an item can trigger a resize of the internal arrays, and another thread reading or writing at that moment sees a half-updated internal structure. Possible results:
  - An exception: `IndexOutOfRangeException`, or `InvalidOperationException` (.NET detected that the internal state is corrupted)
  - Wrong or lost values: two threads both "read 5, add 1, write 6", and one of the additions disappears
  - An infinite loop: the internal chains get linked into a cycle, a lookup never finishes, and a CPU core sits at 100%. This was well known on .NET Framework; modern .NET detects most of these cases and throws `InvalidOperationException` instead, but detection is not guaranteed
- **If several threads write, wrap it in a `lock` yourself**: every read and every write goes inside the same lock, so only one thread is in at a time.

#### ConcurrentDictionary: built for multiple threads

- **Reads take no lock**: `TryGetValue` and indexer reads never wait for a lock, which works well when reads far outnumber writes.
- **Writes use striped locks**: the internals are split into several stripes, each with its own lock. Two threads changing different stripes proceed in parallel instead of forming a single queue.
- **Atomic operations**: these methods combine "check" and "change" into one step that no other thread can cut into:

| Method | What it does |
| --- | --- |
| `TryAdd(key, value)` | Adds only if the key is missing; returns whether it succeeded and never overwrites |
| `TryRemove(key, out value)` | Removes only if present, and hands you the removed value |
| `TryUpdate(key, newValue, comparisonValue)` | Changes the value to `newValue` only if it currently equals `comparisonValue` |
| `GetOrAdd(key, valueFactory)` | Returns the existing value, or creates and adds one |
| `AddOrUpdate(key, addValue, updateFactory)` | Adds if missing, otherwise computes a new value from the current one |

- **Enumeration never throws, but it is not a snapshot**: adding or removing items during a `foreach` (from another thread, or even your own) causes no error, but the loop may or may not see those changes. When you need a fixed copy, use `ToArray()`.
- **`Count`, `Keys`, `Values` and `ToArray` are expensive**: to return a consistent answer they must take every stripe lock at once, which pauses all writers. Calling them repeatedly in a loop or a hot path slows the whole program down. Measured: reading `Count` once takes about 231 ns, `IsEmpty` only about 2.4 ns.

#### The check-then-act race

```csharp
if (!checkThenAct.ContainsKey("config"))          // 先檢查……
    checkThenAct["config"] = CreateExpensive();   // ……再動作：兩步之間別人也通過了檢查
```

Even with a `ConcurrentDictionary`, `ContainsKey` and the assignment are each safe on their own, but not together: several threads can pass the check at the same time, each builds its own object, later writes overwrite earlier ones, and different threads may end up holding different objects. Use `GetOrAdd` instead, which turns "add only if missing" into a single atomic operation.

For the same reason, `dict[key] = dict[key] + 1` is two steps, a read and then a write. To increment, use `AddOrUpdate(key, 1, (_, old) => old + 1)`.

#### A GetOrAdd factory can run more than once

To avoid holding a lock for long, `GetOrAdd(key, valueFactory)` **runs the factory outside the lock**. When several threads find the key missing at the same time, each of them may run the factory; only one result is stored and everyone gets that one, but the factory has already run several times.

That is fine when the factory is cheap and has no side effects. If it is expensive (a database call, reading a large file) or has side effects (sending an email, charging a card), store a `Lazy<T>` instead:

```csharp
var lazy = new ConcurrentDictionary<string, Lazy<string>>();
string value = lazy.GetOrAdd("config", _ => new Lazy<string>(CreateExpensive)).Value;
```

Creating a `Lazy<T>` object is cheap, and even if a few extra ones are created only one is stored in the dictionary. The expensive `CreateExpensive` only runs when `.Value` is read, and `Lazy<T>` guarantees by default that it runs once. The update factory of `AddOrUpdate` also runs outside the lock and may be retried.

#### Measured with BenchmarkDotNet

The numbers below come from the BenchmarkDotNet reports produced by [`benchmarks/38-dictionary-benchmarks`](../../benchmarks/38-dictionary-benchmarks/README.md) in the Release configuration on .NET 11: the [single-thread report](../../benchmarks/38-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md) and the [concurrent-write report](../../benchmarks/38-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md). The machine and .NET version are recorded at the top of each report; absolute times change from machine to machine, so focus on the ratios.

| Operation | `Dictionary` | `ConcurrentDictionary` | Notes |
| --- | --- | --- | --- |
| Add 1,000 items | 7.11 μs, 73,168 B allocated | 38.06 μs (5.37×), 149,096 B allocated | writes take a lock, and each item allocates more memory |
| 1,000 lookups (`TryGetValue`) | 1.64 μs | 1.29 μs (0.79×) | reads take no lock, so lookups are not slower; `FrozenDictionary` needs only 0.53 μs (0.32×) |
| Read `Count` once | 0.97 ns (just a field read) | 230.6 ns (237×) | takes every stripe lock; `IsEmpty` needs only 2.4 ns |
| `ToArray` | 0.86 μs | 1.30 μs (1.52×) | also takes every stripe lock |
| 4 threads incrementing at once (per increment) | 70.7 ns (`Dictionary` + `lock`) | 41.4 ns (`AddOrUpdate`, 0.59×) | with several writers, striped locks beat one big lock |

So on a single thread, `Dictionary` wins mainly on writes: more than 5 times faster, with half the allocations. For plain lookups the two are about even, and in this report `ConcurrentDictionary` was even slightly faster; for data that is only read once built, `FrozenDictionary` is another 2 to 3 times faster. The multithreaded write numbers depend heavily on contention and vary between runs, but `AddOrUpdate` has consistently beaten `Dictionary` + `lock`.

#### How to choose

| Situation | Choice |
| --- | --- |
| Only one thread uses it | `Dictionary` |
| Built once, then only read (configuration loaded at startup, lookup tables) | `Dictionary`, or `FrozenDictionary` from .NET 8 on (slower to build, faster to read; [Chapter 13](../../02-fundamentals/13-iterators-and-collections/README.md) compares it with read-only and immutable collections) |
| Many threads read and write at once, each operation touching a single key | `ConcurrentDictionary` |
| One operation must change several keys and keep them consistent (a transfer, for example) | Your own `lock`; `ConcurrentDictionary` can't help here |

`ConcurrentDictionary` only guarantees that a single operation is atomic. A transfer is "subtract 100 from A, add 100 to B", and between the two steps other threads see money temporarily missing. To make the two steps look like one, put them and the reads inside the same lock.

### Example code

The example has eight parts and starts 8 threads at the same moment so races show up more easily.

```csharp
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
```

Results from one run (timings and numbers change every run; multithreading bugs simply don't fail the same way twice):

- **Part 1**: adding and reading 1 million items on one thread is clearly slower with `ConcurrentDictionary`. This part times itself with `Stopwatch` in the Debug configuration, which only shows the rough direction; for a proper comparison see "Measured with BenchmarkDotNet" above.
- **Part 2**: the unlocked `Dictionary` throws `IndexOutOfRangeException` or `InvalidOperationException`. `Dictionary + lock` and `AddOrUpdate` both reach the correct 800000. A `ConcurrentDictionary` updated with "read, then write" ends up around 650,000, so roughly 15% of the increments are lost.
- **Part 4**: `ContainsKey` followed by assignment creates the object 8 times, and the threads end up with 6 to 8 different objects. `GetOrAdd(factory)` also creates it 8 times, but every thread gets the same object. Storing a `Lazy<T>` creates it only once.
- **Part 5**: adding to a `Dictionary` while enumerating it throws `InvalidOperationException`; the `ConcurrentDictionary` throws nothing, and the loop sees items that were added after it started.
- **Part 6**: calling `Count` 100,000 times is orders of magnitude slower on `ConcurrentDictionary` than on `Dictionary`. This is also only a rough `Stopwatch` illustration; the cost per call is in the BenchmarkDotNet report.
- **Part 8**: without a lock spanning both keys, the reader sees a total other than 1000 millions of times; with transfers and reads inside the same lock, it sees it 0 times.

### Common mistakes

- **Assuming "I only read" makes it safe**: concurrent reads are safe only if nobody writes at the same time. One background thread that occasionally refreshes a cache is enough to make every reader fail.
- **Locking only the writes**: when protecting a `Dictionary` with `lock`, the reads must go inside the same lock too, or they can still see a half-written internal structure.
- **Assuming ConcurrentDictionary makes everything safe**: `ContainsKey` then assign, `dict[key]++`, read then write are all two individually safe operations glued together, and the combination still races.
- **Side effects in a GetOrAdd factory**: the factory may run several times, so emails, charges and database writes can happen twice. Store a `Lazy<T>`, or move the side effect out of the factory.
- **Calling Count or Keys in a loop**: every call takes all the stripe locks. Use `IsEmpty` to check for emptiness, and take a `ToArray()` snapshot when you need the keys more than once.
- **Treating enumeration as a snapshot**: what a `foreach` over a `ConcurrentDictionary` sees can mix the state before and during the loop, so don't use it for totals that must be consistent.
- **Using ConcurrentDictionary as a work queue**: when one side adds work and the other takes it out and processes it, you want a producer/consumer queue (`Channel<T>`, `BlockingCollection<T>` and so on); see [Chapter 39](../39-producer-consumer-queues/README.md).

### Sources and further reading

- [Microsoft Learn: Dictionary&lt;TKey,TValue&gt; class (including its thread-safety remarks)](https://learn.microsoft.com/dotnet/api/system.collections.generic.dictionary-2)
- [Microsoft Learn: ConcurrentDictionary&lt;TKey,TValue&gt; class](https://learn.microsoft.com/dotnet/api/system.collections.concurrent.concurrentdictionary-2)
- [Microsoft Learn: Thread-safe collections](https://learn.microsoft.com/dotnet/standard/collections/thread-safe/)
- [Microsoft Learn: When to use a thread-safe collection](https://learn.microsoft.com/dotnet/standard/collections/thread-safe/when-to-use-a-thread-safe-collection)
- [Microsoft Learn: How to add and remove items from a ConcurrentDictionary](https://learn.microsoft.com/dotnet/standard/collections/thread-safe/how-to-add-and-remove-items)
- [Microsoft Learn: Lazy&lt;T&gt; class](https://learn.microsoft.com/dotnet/api/system.lazy-1)
- [Microsoft Learn: FrozenDictionary&lt;TKey,TValue&gt; class](https://learn.microsoft.com/dotnet/api/system.collections.frozen.frozendictionary-2)
- [Chapter 40: Locking in .NET — lock vs System.Threading.Lock vs SemaphoreSlim](../40-locking-in-dotnet/README.md)

All links were opened and checked on 2026-12-20. The performance figures in this note come from this repository's [BenchmarkDotNet reports](../../benchmarks/38-dictionary-benchmarks/README.md), which record the machine they were measured on.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/38-dictionary-vs-concurrent-dictionary
dotnet run
```

The whole run takes about 5 to 10 seconds. Multithreaded results can differ on every run, which is exactly what this note is about. Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../37-performance-and-memory/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../39-producer-consumer-queues/README.md)
