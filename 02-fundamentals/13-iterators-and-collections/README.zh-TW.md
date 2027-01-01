# 第 13 章：迭代器與集合深入

[English](README.md) ｜ 繁體中文

`foreach` 可以走訪清單、字典，也可以走訪自己寫的方法。這一章先看它背後怎麼運作、`yield return` 為什麼能「暫停」，再整理各種集合的專長，以及唯讀、不可變和凍結集合差在哪裡。

前置知識：[第 5 章 迴圈](../../01-get-started/05-loops/README.zh-TW.md)（`yield return` 入門）、[第 6 章 陣列與 List](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)、[第 9 章 繼承、多型與介面](../09-inheritance-and-interfaces/README.zh-TW.md)。

### 重點摘要

- `foreach` 就是反覆呼叫 `MoveNext()`，再讀 `Current`
- 有 `yield return` 的方法，呼叫時**一行都不會執行**，要到走訪才開始
- 每走訪一次就從頭執行一次；結果要用很多次，就先 `ToList()`
- 走訪時不能增加元素；要依條件刪除，用 `RemoveAll`
- 查「有沒有」用 `HashSet`，不要用 `List.Contains`
- `IReadOnlyList<T>` 只是不讓你從這裡改，資料仍然可能變；真的不變要用 `Immutable` 或 `Frozen`

### 觀念講解

**比喻：** `List` 像一整盤做好的壽司，全部都在桌上。迭代器像坐在吧檯點餐：你說「下一個」，師傅才捏一個，不吃了就走，後面的不會做。好處是不浪費、可以吃不完的長；但客人走了再來，師傅要從第一個重新捏。

#### `foreach` 與 `yield return`

`foreach` 編譯後大致是範例第 1 段的樣子：取得列舉器、`MoveNext()` 往下一個走、`Current` 讀目前的值，最後 `Dispose()`。

有 `yield return` 的方法，編譯器會改寫成一個類別，這叫**狀態機**：區域變數變成欄位，再用一個數字記住「上次停在哪裡」。`MoveNext()` 就從那裡繼續執行到下一個 `yield return`。所以：

- **呼叫時不執行。** 範例第 2 段先印出「已經呼叫 CountTo」，走訪開始才印「開始」。參數檢查也會延後，怎麼避免見[第 25 章](../../04-linq/25-linq-in-depth/README.zh-TW.md)。
- **提早離開也會收尾。** `break` 之後 3 沒有被算出來，但 `finally` 有執行，因為 `foreach` 最後會呼叫 `Dispose()`。自己呼叫 `MoveNext()` 卻忘了 `Dispose()`，就不會收尾。
- **走訪兩次，做兩次。** 第 3 段的 `Count()` 和 `First()` 各讀了一次來源。來源是檔案或資料庫時，不只慢，兩次的內容還可能不同。
- **可以沒有盡頭。** 費氏數列用 `while (true)`，拿 10 個就停；但對它呼叫 `ToList()` 就不會結束。

限制：有 `catch` 的 `try` 裡不能寫 `yield return`（CS1626），參數也不能是 `ref`、`in`、`out`（CS1623）。

**什麼時候寫迭代器：** 資料很多、可能用不到全部、或一邊讀一邊處理。資料不多又會用很多次，直接回傳清單比較簡單。非同步的版本 `IAsyncEnumerable<T>` 見[第 27 章](../../05-asynchronous-programming/27-advanced-async/README.zh-TW.md)。

#### 走訪時修改

`List` 在走訪中被改變，下一次 `MoveNext()` 就丟 `InvalidOperationException`。刪除用 `RemoveAll`，或從後面往前用 `for` 迴圈。`Dictionary` 和 `HashSet` 從 .NET Core 3.0 起，走訪時可以呼叫 `Remove`，增加仍然不行。

#### 依用途選集合

| 需要 | 用 |
| --- | --- |
| 依順序放、用索引讀 | `List<T>` |
| 有沒有、去除重複、交集差集 | `HashSet<T>` |
| 用鍵找值 | `Dictionary<TKey, TValue>`（見[第 24 章](../../04-linq/24-dictionary-and-linq/README.zh-TW.md)） |
| 一直保持排序 | `SortedSet<T>`、`SortedDictionary<TKey, TValue>` |
| 先進先出、後進先出 | `Queue<T>`、`Stack<T>` |
| 依優先順序取出 | `PriorityQueue<TElement, TPriority>`（同樣優先時，不保證先放的先出來） |
| 多個執行緒一起改 | `ConcurrentDictionary` 等（見[第 37 章](../../07-advanced-topics/37-dictionary-vs-concurrent-dictionary/README.zh-TW.md)） |

`HashSet` 和 `Dictionary` 靠雜湊碼直接跳到位置，不用一個一個找。字串要忽略大小寫，在建立時傳入比較子，不要每次查詢前都 `ToLower()`。

#### 唯讀、不可變、凍結

| | 可以從這裡改 | 原本的資料改了會跟著變 | 適合 |
| --- | --- | --- | --- |
| `IReadOnlyList<T>` | 不行，但可以轉型回去改 | 會 | 方法的參數與回傳型別，表示「請不要改」 |
| `ReadOnlyCollection<T>` | 不行 | 會 | 把內部的清單公開給別人看 |
| `ImmutableArray<T>`、`ImmutableList<T>` | 不行，`Add` 回傳新的一份 | 不會 | 多個地方共用、偶爾產生新版本 |
| `FrozenSet<T>`、`FrozenDictionary<TKey, TValue>` | 不行，也沒有 `Add` | 不會 | 啟動時建立一次，之後大量查詢 |

`ImmutableArray<T>` 是 `struct`，`default` 是「還沒初始化」，直接使用會丟例外；空的要寫 `[]`。

#### 量測結果

下面都是 1,000 個元素，取自[量測專案](../../benchmarks/13-collections-benchmarks/README.zh-TW.md)（i7-12700、.NET 11.0.1）：

| 每個字串都查一次 | 時間 | 用 1,000 個字串建立 |
| --- | --- | --- |
| `List<T>` | 1,810 μs（120.72 倍） | — |
| `HashSet<T>` | 15.0 μs（1.00 倍） | 19.0 μs（1.00 倍） |
| `FrozenSet<T>` | 13.6 μs（0.91 倍） | 104 μs（5.49 倍） |
| `ImmutableHashSet<T>` | 43.4 μs（2.89 倍） | 189 μs（9.95 倍） |

| 一個一個加入 1,000 個整數 | 時間 | 配置的記憶體 |
| --- | --- | --- |
| `List<T>` | 2.2 μs（1.00 倍） | 8 KB |
| `ImmutableList<T>.Add` | 172 μs（79.47 倍） | 491 KB |
| `ImmutableArray<T>.Add` | 251 μs（115.86 倍） | 1,980 KB |
| `ImmutableArray<T>.Builder` | 3.0 μs（1.40 倍） | 12 KB |

| 走訪 1,000 個整數 | 時間 |
| --- | --- |
| `List<T>` | 606 ns（1.00 倍） |
| `ImmutableArray<T>` | 458 ns（0.76 倍） |
| `ImmutableList<T>` | 8.2 μs（13.46 倍） |
| 包一層 `yield return` | 2.8 μs（4.70 倍） |

- **查詢**：`List.Contains` 要從頭找，資料越多差距越大。
- **`FrozenSet`** 建立慢了 5 倍多，這組字串的查詢只快 9%，要查很多輪才划算。快多少和鍵的內容有關（[第 37 章](../../07-advanced-topics/37-dictionary-vs-concurrent-dictionary/README.zh-TW.md)用整數當鍵，查詢時間只要三分之一），用自己的資料量過再決定。
- **不可變集合不要一個一個 `Add`**，每次都產生新的一份。先用 `Builder`，或用 `[.. 來源]` 一次建立。
- **`ImmutableList`** 內部是樹，走訪和索引都比較慢。只讀的資料優先用 `ImmutableArray`。

### 範例程式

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

執行結果：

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

### C# 版本小知識

- **`foreach`（C# 1.0）**、**`yield return` 與泛型集合（C# 2.0）**。
- **集合初始設定式（C# 3.0）**、**集合運算式 `[1, 2, .. other]`（C# 12）**。
- **`[with(...), ...]` 傳引數給集合的建構函式（C# 15）**：範例第 7 段用它傳入比較子。

集合運算式見[第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **對同一個 `IEnumerable<T>` 走訪好幾次**：先 `ToList()`，或把參數改成 `IReadOnlyList<T>`。
- **用 `yield return` 讀檔案，卻在走訪前就關掉檔案**：`using` 要寫在迭代器**裡面**。
- **回傳內部的 `List<T>`**：別人可以直接改掉你的資料。回傳 `AsReadOnly()` 或不可變集合。
- **以為 `IReadOnlyList<T>` 不會變**：它只是唯讀的窗戶。
- **忘記接住 `Immutable` 的結果**：`list.Add(x);` 沒有存回去，等於什麼都沒做。
- **把自訂型別放進 `HashSet`，卻沒有寫相等的規則**：內容相同的 `class` 會被當成不同的。用 `record`（見[第 10 章](../10-records-and-structs/README.zh-TW.md)）。

### 資料來源與延伸閱讀

- [Microsoft Learn：迭代器](https://learn.microsoft.com/zh-tw/dotnet/csharp/iterators)、[yield 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/yield)
- [Microsoft Learn：集合與資料結構](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/)、[選取集合類別](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/selecting-a-collection-class)
- [Microsoft Learn：集合運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/collection-expressions)
- [Microsoft Learn：System.Collections.Immutable 命名空間](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.immutable)、[System.Collections.Frozen 命名空間](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.frozen)

以上連結皆於 2027-01-01 實際開啟確認。編譯錯誤 CS1623、CS1626，以及走訪 `Dictionary` 與 `HashSet` 時可以移除、不能增加，在 repo 外的暫存專案實際確認過；效能數字出自本 repo 的 BenchmarkDotNet 報告。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/13-iterators-and-collections
dotnet run
```

---

[← 上一章](../12-pattern-matching/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../14-solid-principles/README.zh-TW.md)
