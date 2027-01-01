# Chapter 13: Iterators and collections in depth

English ｜ [繁體中文](README.zh-TW.md)

`foreach` walks through lists and dictionaries, and also through methods you write. This chapter looks at how it works and why `yield return` can "pause", then sorts out what each collection is good at and how read-only, immutable and frozen collections differ.

Background: [Chapter 5 Loops](../../01-get-started/05-loops/README.md) (an introduction to `yield return`), [Chapter 6 Arrays and List](../../01-get-started/06-arrays-and-lists/README.md), [Chapter 9 Inheritance, polymorphism and interfaces](../09-inheritance-and-interfaces/README.md).

### At a glance

- `foreach` is calling `MoveNext()` repeatedly and reading `Current`
- Calling a method with `yield return` runs **none of its lines**; it starts when you iterate
- Every iteration runs it again from the start; if you need the results many times, call `ToList()` first
- You can't add elements while iterating; to remove by a condition, use `RemoveAll`
- To ask "is it there?", use a `HashSet`, not `List.Contains`
- `IReadOnlyList<T>` only stops you from changing the data here; it may still change. For data that really doesn't change, use `Immutable` or `Frozen`

### Concepts

**Analogy:** a `List` is a finished platter of sushi, all of it on the table. An iterator is sitting at the counter: the chef makes one when you say "next", and if you leave, the rest is never made. Nothing is wasted and the menu can be endless, but if you leave and come back, the chef starts again from the first piece.

#### `foreach` and `yield return`

Compiled, `foreach` looks roughly like section 1: get an enumerator, move on with `MoveNext()`, read the value from `Current`, and finally call `Dispose()`.

The compiler rewrites a method with `yield return` into a class called a **state machine**: local variables become fields, and a number remembers where it stopped. `MoveNext()` continues from there to the next `yield return`. So:

- **Calling doesn't run it.** Section 2 prints "already called CountTo" first and "start" only when iteration begins. Argument checks are delayed too; [Chapter 25](../../04-linq/25-linq-in-depth/README.md) shows how to avoid that.
- **Leaving early still cleans up.** After `break`, 3 is never produced, but `finally` runs, because `foreach` calls `Dispose()` at the end. If you call `MoveNext()` yourself and forget `Dispose()`, it doesn't.
- **Iterating twice does it twice.** In section 3, `Count()` and `First()` each read the source. If that's a file or a database it's slow, and the contents may even differ between the two.
- **It can be endless.** The Fibonacci sequence uses `while (true)` and stops after 10; but calling `ToList()` on it never finishes.

Limits: `yield return` isn't allowed in a `try` that has a `catch` (CS1626), and parameters can't be `ref`, `in` or `out` (CS1623).

**When to write an iterator:** there's a lot of data, you may not need all of it, or you process it while reading. If there isn't much and you use it many times, returning a list is simpler. For the asynchronous version, `IAsyncEnumerable<T>`, see [Chapter 27](../../05-asynchronous-programming/27-advanced-async/README.md).

#### Changing while iterating

If a `List` changes during iteration, the next `MoveNext()` throws `InvalidOperationException`. To remove, use `RemoveAll` or a `for` loop from the end. Since .NET Core 3.0, `Dictionary` and `HashSet` allow `Remove` while iterating, but still not adding.

#### Choosing a collection by purpose

| Need | Use |
| --- | --- |
| keep an order, read by index | `List<T>` |
| is it there, no duplicates, intersections and differences | `HashSet<T>` |
| find a value by key | `Dictionary<TKey, TValue>` (see [Chapter 24](../../04-linq/24-dictionary-and-linq/README.md)) |
| always sorted | `SortedSet<T>`, `SortedDictionary<TKey, TValue>` |
| first in first out, last in first out | `Queue<T>`, `Stack<T>` |
| take out by priority | `PriorityQueue<TElement, TPriority>` (equal priorities aren't guaranteed to come out in order) |
| several threads changing it together | `ConcurrentDictionary` and others (see [Chapter 38](../../07-advanced-topics/38-dictionary-vs-concurrent-dictionary/README.md)) |

`HashSet` and `Dictionary` use a hash code to jump straight to the place instead of searching one by one. To ignore case in strings, pass a comparer when creating the collection rather than calling `ToLower()` before every lookup.

#### Read-only, immutable, frozen

| | Can be changed from here | Follows changes to the original data | Good for |
| --- | --- | --- | --- |
| `IReadOnlyList<T>` | no, but it can be cast back and changed | yes | parameter and return types that say "please don't change this" |
| `ReadOnlyCollection<T>` | no | yes | showing an internal list to others |
| `ImmutableArray<T>`, `ImmutableList<T>` | no; `Add` returns a new one | no | sharing in several places, with an occasional new version |
| `FrozenSet<T>`, `FrozenDictionary<TKey, TValue>` | no, and there's no `Add` | no | created once at startup and then looked up a lot |

`ImmutableArray<T>` is a `struct`; its `default` means "not initialized", and using it throws. Write `[]` for an empty one.

#### Measurements

All with 1,000 elements, from the [benchmark project](../../benchmarks/13-collections-benchmarks/README.md) (i7-12700, .NET 11.0.1):

| Looking up each string once | Time | Creating it from 1,000 strings |
| --- | --- | --- |
| `List<T>` | 1,810 μs (120.72×) | — |
| `HashSet<T>` | 15.0 μs (1.00×) | 19.0 μs (1.00×) |
| `FrozenSet<T>` | 13.6 μs (0.91×) | 104 μs (5.49×) |
| `ImmutableHashSet<T>` | 43.4 μs (2.89×) | 189 μs (9.95×) |

| Adding 1,000 integers one by one | Time | Memory allocated |
| --- | --- | --- |
| `List<T>` | 2.2 μs (1.00×) | 8 KB |
| `ImmutableList<T>.Add` | 172 μs (79.47×) | 491 KB |
| `ImmutableArray<T>.Add` | 251 μs (115.86×) | 1,980 KB |
| `ImmutableArray<T>.Builder` | 3.0 μs (1.40×) | 12 KB |

| Iterating over 1,000 integers | Time |
| --- | --- |
| `List<T>` | 606 ns (1.00×) |
| `ImmutableArray<T>` | 458 ns (0.76×) |
| `ImmutableList<T>` | 8.2 μs (13.46×) |
| wrapped in `yield return` | 2.8 μs (4.70×) |

- **Lookup**: `List.Contains` searches from the start, so the gap grows with the data.
- **`FrozenSet`** takes more than 5 times as long to create, and with these strings lookups are only 9% faster, so it pays off only after many rounds. How much faster depends on the keys (in [Chapter 38](../../07-advanced-topics/38-dictionary-vs-concurrent-dictionary/README.md), with integer keys, lookups take a third of the time), so measure with your own data.
- **Don't `Add` to an immutable collection one by one**: each call makes a new one. Use a `Builder`, or create it at once with `[.. source]`.
- **`ImmutableList`** is a tree inside, so iterating and indexing are slower. For data you only read, prefer `ImmutableArray`.

### Example code

```csharp
using System.Collections;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;

// ===== 1. foreach 背後：一直問「還有下一個嗎」 =====
Console.WriteLine("== 1. foreach 拆開來看 ==");
List<string> drinks = ["紅茶", "綠茶"];
using (IEnumerator<string> e = ((IEnumerable<string>)drinks).GetEnumerator())
{
    while (e.MoveNext())                    // 往下一個走，沒有了就回傳 false
    {
        Console.WriteLine(e.Current);       // 目前的這一個
    }
}

// ===== 2. yield return：執行到一半會暫停 =====
Console.WriteLine("\n== 2. 誰先誰後 ==");
IEnumerable<int> numbers = CountTo(3);      // 這一行什麼都不會印：方法還沒開始執行
Console.WriteLine("已經呼叫 CountTo");
foreach (int n in numbers)
{
    Console.WriteLine($"  收到 {n}");
    if (n == 2)
    {
        break;                              // 提早離開：3 不會被算出來，但 finally 會執行
    }
}

static IEnumerable<int> CountTo(int max)
{
    Console.WriteLine("  開始");
    try
    {
        for (int i = 1; i <= max; i++)
        {
            Console.WriteLine($"  算出 {i}");
            yield return i;                 // 交出一個值，暫停在這裡
        }
    }
    finally
    {
        Console.WriteLine("  收尾");         // 走完或提早離開都會執行，適合關檔案
    }
}

// ===== 3. 每次走訪都重新執行一遍 =====
Console.WriteLine("\n== 3. 走訪兩次，就做兩次 ==");
int reads = 0;
IEnumerable<string> lines = ReadLines();
Console.WriteLine($"數量 {lines.Count()}，第一筆 {lines.First()}，讀了 {reads} 次");
reads = 0;
List<string> saved = ReadLines().ToList();  // 先存起來
Console.WriteLine($"數量 {saved.Count}，第一筆 {saved[0]}，讀了 {reads} 次");

IEnumerable<string> ReadLines()
{
    reads++;                                // 假裝每次都要重新開檔案
    yield return "第一行";
    yield return "第二行";
}

// ===== 4. 沒有盡頭的序列、走訪樹狀資料 =====
Console.WriteLine("\n== 4. 迭代器適合做的事 ==");
Console.WriteLine($"費氏數列前 10 個：{string.Join(" ", Fibonacci().Take(10))}");
Folder root = new("文件", [new("照片", [new("2026", [])]), new("報表", [])]);
foreach ((string name, int depth) in Walk(root))
{
    Console.WriteLine($"{new string(' ', depth * 2)}{name}");
}

static IEnumerable<long> Fibonacci()
{
    (long a, long b) = (0, 1);
    while (true)                            // 不會卡住：沒有人要下一個，就不會往下跑
    {
        yield return a;
        (a, b) = (b, a + b);
    }
}

static IEnumerable<(string Name, int Depth)> Walk(Folder folder, int depth = 0)
{
    yield return (folder.Name, depth);
    foreach (Folder child in folder.Children)
    {
        foreach ((string Name, int Depth) item in Walk(child, depth + 1))
        {
            yield return item;
        }
    }
}

// ===== 5. 讓自己的型別可以用 foreach =====
Console.WriteLine("\n== 5. 自己的集合 ==");
Playlist playlist = new();
playlist.Add("晴天");
playlist.Add("稻香");
Console.WriteLine(string.Join("、", playlist));          // 實作 IEnumerable<T>，就能用 foreach、LINQ 和 string.Join

// ===== 6. 走訪時不能改 =====
Console.WriteLine("\n== 6. 走訪時修改 ==");
List<int> scores = [50, 80, 40, 90];
try
{
    foreach (int score in scores)
    {
        if (score < 60)
        {
            scores.Remove(score);
        }
    }
}
catch (InvalidOperationException)
{
    Console.WriteLine("foreach 裡移除：InvalidOperationException");
}

scores = [50, 80, 40, 90];
scores.RemoveAll(score => score < 60);
Console.WriteLine($"RemoveAll：{string.Join("、", scores)}");

// ===== 7. 依用途選集合 =====
Console.WriteLine("\n== 7. 各有專長的集合 ==");
HashSet<string> seen = [with(StringComparer.OrdinalIgnoreCase), "Tea", "TEA", "Coffee"];   // C# 15：with 傳入比較子
Console.WriteLine($"HashSet 不重複：{seen.Count} 個；再加 tea：{seen.Add("tea")}");
HashSet<int> mine = [1, 2, 3], yours = [2, 3, 4];
Console.WriteLine($"交集 {string.Join(" ", mine.Intersect(yours))}，差集 {string.Join(" ", mine.Except(yours))}");

Queue<string> queue = new(["先來", "後到"]);
Stack<string> stack = new(["先放", "後放"]);
Console.WriteLine($"Queue 先拿到：{queue.Dequeue()}；Stack 先拿到：{stack.Pop()}");

PriorityQueue<string, int> emergency = new();
emergency.Enqueue("感冒", 3);
emergency.Enqueue("骨折", 1);                            // 數字小的先出來
Console.WriteLine($"PriorityQueue 先拿到：{emergency.Dequeue()}");

// ===== 8. 唯讀、不可變、凍結 =====
Console.WriteLine("\n== 8. 唯讀、不可變、凍結 ==");
List<string> source = ["紅茶"];
ReadOnlyCollection<string> view = source.AsReadOnly();   // 唯讀的「窗戶」：看得到，不能從這裡改
ImmutableList<string> immutable = [.. source];           // 不可變：自己的一份
FrozenSet<string> frozen = source.ToFrozenSet();         // 凍結：自己的一份，為查詢最佳化
source.Add("綠茶");
Console.WriteLine($"原本的清單加一個之後：唯讀 {view.Count}、不可變 {immutable.Count}、凍結 {frozen.Count}");

ImmutableList<string> added = immutable.Add("烏龍");      // 回傳新的一份，原本的不變
Console.WriteLine($"不可變的 Add：原本 {immutable.Count} 個，新的 {added.Count} 個");

IReadOnlyList<string> exposed = source;                  // 只是換個型別看，轉回去還是改得到
((List<string>)exposed).Clear();
Console.WriteLine($"IReadOnlyList 轉回 List 清空：剩 {source.Count} 個");

ImmutableArray<int> uninitialized = default;             // struct：default 不是空的，是還沒初始化
Console.WriteLine($"ImmutableArray 的 default：IsDefault = {uninitialized.IsDefault}");

// ---- 型別 ----
record Folder(string Name, List<Folder> Children);

class Playlist : IEnumerable<string>
{
    private readonly List<string> _songs = [];

    public void Add(string song) => _songs.Add(song);

    public IEnumerator<string> GetEnumerator()
    {
        foreach (string song in _songs)
        {
            yield return song;              // 編譯器幫你做出 IEnumerator<string>
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();   // 舊介面也要有，直接轉給上面那個
}
```

Output:

```
== 1. foreach 拆開來看 ==
紅茶
綠茶

== 2. 誰先誰後 ==
已經呼叫 CountTo
  開始
  算出 1
  收到 1
  算出 2
  收到 2
  收尾

== 3. 走訪兩次，就做兩次 ==
數量 2，第一筆 第一行，讀了 2 次
數量 2，第一筆 第一行，讀了 1 次

== 4. 迭代器適合做的事 ==
費氏數列前 10 個：0 1 1 2 3 5 8 13 21 34
文件
  照片
    2026
  報表

== 5. 自己的集合 ==
晴天、稻香

== 6. 走訪時修改 ==
foreach 裡移除：InvalidOperationException
RemoveAll：80、90

== 7. 各有專長的集合 ==
HashSet 不重複：2 個；再加 tea：False
交集 2 3，差集 1
Queue 先拿到：先來；Stack 先拿到：後放
PriorityQueue 先拿到：骨折

== 8. 唯讀、不可變、凍結 ==
原本的清單加一個之後：唯讀 2、不可變 1、凍結 1
不可變的 Add：原本 1 個，新的 2 個
IReadOnlyList 轉回 List 清空：剩 0 個
ImmutableArray 的 default：IsDefault = True
```

What the output shows, section by section:

- **Section 1**: a hand-written loop over the enumerator prints the same as `foreach` would.
- **Section 2**: "already called" comes before "start"; values are produced and received in turn; after `break`, 3 isn't produced but the cleanup runs.
- **Section 3**: `Count()` and `First()` on the iterator read the source twice; on the saved list, once.
- **Section 4**: ten numbers from an endless sequence, and a folder tree walked recursively.
- **Section 5**: a type that implements `IEnumerable<T>` works with `string.Join`, `foreach` and LINQ.
- **Section 6**: removing inside `foreach` throws; `RemoveAll` works.
- **Section 7**: a case-insensitive set ignores "TEA" and "tea"; the queue gives the first in, the stack the last in, and the priority queue the smallest number.
- **Section 8**: after the source grows, the read-only view shows 2 while the immutable and frozen copies stay at 1; `Add` returns a new list; `IReadOnlyList` can be cast back and cleared; the `default` of `ImmutableArray` is uninitialized.

### C# version notes

- **`foreach` (C# 1.0)**, **`yield return` and generic collections (C# 2.0)**.
- **Collection initializers (C# 3.0)**, **collection expressions `[1, 2, .. other]` (C# 12)**.
- **`[with(...), ...]` passes arguments to the collection's constructor (C# 15)**: section 7 uses it for the comparer.

For collection expressions, see [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Iterating the same `IEnumerable<T>` several times**: call `ToList()` first, or make the parameter `IReadOnlyList<T>`.
- **Reading a file with `yield return` but closing it before iteration**: the `using` belongs **inside** the iterator.
- **Returning an internal `List<T>`**: others can change your data. Return `AsReadOnly()` or an immutable collection.
- **Thinking an `IReadOnlyList<T>` never changes**: it's only a read-only window.
- **Forgetting to keep the result of an `Immutable` method**: `list.Add(x);` without storing the result does nothing.
- **Putting your own type in a `HashSet` without defining equality**: `class` objects with the same contents count as different. Use a `record` (see [Chapter 10](../10-records-and-structs/README.md)).

### Sources and further reading

- [Microsoft Learn: Iterators](https://learn.microsoft.com/dotnet/csharp/iterators), [yield statement](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/yield)
- [Microsoft Learn: Collections and data structures](https://learn.microsoft.com/dotnet/standard/collections/), [Selecting a collection class](https://learn.microsoft.com/dotnet/standard/collections/selecting-a-collection-class)
- [Microsoft Learn: Collection expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions)
- [Microsoft Learn: System.Collections.Immutable namespace](https://learn.microsoft.com/dotnet/api/system.collections.immutable), [System.Collections.Frozen namespace](https://learn.microsoft.com/dotnet/api/system.collections.frozen)

All links were opened and checked on 2027-01-01. The compile errors CS1623 and CS1626, and being able to remove but not add while iterating `Dictionary` and `HashSet`, were confirmed in scratch projects outside the repository; the performance figures come from this repository's BenchmarkDotNet reports.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/13-iterators-and-collections
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../12-pattern-matching/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../14-solid-principles/README.md)
