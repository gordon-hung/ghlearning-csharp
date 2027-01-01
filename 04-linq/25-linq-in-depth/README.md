# Chapter 25: LINQ in depth

English ｜ [繁體中文](README.zh-TW.md)

[Chapter 24](../24-dictionary-and-linq/README.md) used LINQ to filter, sort and group. This chapter looks at how a query really runs: when it reads the data, how many times, and where. It then covers the common operators that are easy to get wrong, and ends with writing an operator of your own.

### At a glance

- Deferred execution comes in two kinds: `Where` and `Select` work item by item; `OrderBy` and `GroupBy` have to read everything first
- Walking through the same query twice reads the source twice; call `ToList()` first if you'll reuse the result
- `IEnumerable<T>` runs in memory, while `IQueryable<T>` records the conditions and hands them to the database; the declared type of the variable decides which `Where` you get
- `First` means "the first one"; `Single` means "there should be exactly one, otherwise throw"
- `Join` drops items that don't match, and duplicate keys produce more rows; use `LeftJoin` to keep everything on the left
- `SelectMany` flattens a list of lists into one level
- Your own operators: an extension method plus `yield return`, with argument checks kept apart from the `yield`

### Concepts

**Analogy:** a LINQ query is like a conveyor belt in a factory. Writing the query only puts the machines in place; nothing is switched on. The belt starts moving when someone at the end picks up a finished item. `Where` is an inspector beside the belt who glances at each item and lets it pass or takes it off. `OrderBy` is a station that can't line things up until the whole batch has arrived, so everyone after it has to wait.

#### When things run: three kinds of operator

| Kind | When it reads the source | Examples |
| --- | --- | --- |
| Immediate | right when you call it | `ToList`, `ToArray`, `Count`, `Sum`, `First`, `Any` |
| Deferred, streaming | when walked, one item at a time | `Where`, `Select`, `SelectMany`, `Take` |
| Deferred, nonstreaming | when walked, everything before the first result comes out | `OrderBy`, `GroupBy`, `Reverse` |

Section 1 of the example prints a line each time the source hands over an item. `Where` plus `Select` read one and process one; `OrderBy` reads all three before giving its first result; `Take(1)` stops once it has enough, so the other two are never read.

Deferred execution also means that a variable captured by a lambda has the value it holds **when the query is walked**, exactly like the closures in [Chapter 29](../../06-csharp-concepts/29-delegates-and-events/README.md).

#### Multiple enumeration

A query variable stores the instructions, not the result, so each walk runs them from the beginning. Section 2 calls `Count()` and then `Sum()` on the same query, and a source of 3 items is read 6 times. If the source is a file, the network or a database, that's real work done twice; and if the source changes in between, the two answers may not even agree.

If you'll use the result more than once, store it with `ToList()`. Don't add `ToList()` at every step, though, because that allocates lists nobody needs; do it once, where the result starts being reused. When a method takes an `IEnumerable<T>` parameter, assume that callers may pass a query that hasn't run yet.

#### `IEnumerable<T>` and `IQueryable<T>`

Both have a `Where` that looks identical but does something different:

| | `IEnumerable<T>` | `IQueryable<T>` |
| --- | --- | --- |
| The lambda becomes | a delegate (a method that can run) | an expression tree (a description of the condition) |
| Where it runs | in your program's memory | up to the provider; EF Core translates it into SQL for the database |
| Methods you can use | any C# method | only what the provider can translate |

Which `Where` you get depends on the **declared type of the variable**, not on the actual object inside. Section 3 just puts the same `table` in an `IEnumerable<int>` variable, and the `Where` after that is no longer part of the query. With EF Core, the `IQueryable` version sends `WHERE "Price" > 60`; if you turn it into an `IEnumerable` before filtering, the SQL has no `WHERE`, and the whole table is brought into your program to be filtered there. So when you query a database, finish filtering, sorting and paging before the query becomes an `IEnumerable` or you call `ToList()`. For expression trees, see [Chapter 33](../../07-advanced-topics/33-expression-trees/README.md); for EF Core, see [Chapter 46](../../07-advanced-topics/46-ef-core/README.md).

#### `First`, `Single` and their `OrDefault` versions

| Method | 0 items | 1 item | 2 or more |
| --- | --- | --- | --- |
| `First` | throws | returns it | returns the first |
| `FirstOrDefault` | default value | returns it | returns the first |
| `Single` | throws | returns it | throws |
| `SingleOrDefault` | default value | returns it | **throws** |

The exception is always `InvalidOperationException`. When you look something up by ID and "there should only be one", use `Single`, and you'll find out right away if the data is wrong. When any match will do, use `First`; usually you should sort first, or "the first" doesn't mean much.

The default for numbers is 0, so `FirstOrDefault` can't tell "not found" from "found a 0". Specify a default such as `-1`, as the example does, or check with `Any` first.

#### `GroupBy`

Each group from `GroupBy` (an `IGrouping`) has a `Key` and can itself be walked. Some useful variations:

- **Grouping by several fields**: write the key as a tuple, `(o.City, o.Customer)`.
- **Only need the counts**: `CountBy` gives the number of items for each key without building a list for every group.
- **Looking things up repeatedly**: `ToLookup` groups right away and stores the result; a missing key gives an empty sequence instead of an exception.

In memory, every `GroupBy` group carries all its items. For EF Core to translate it into SQL, you usually have to follow it with an aggregate such as `Count()` or `Sum()`.

#### `Join`

Section 6 shows two effects, and neither comes with an error message:

- **Items that don't match disappear**: 阿傑 has no member record, so he isn't in the result of `Join`.
- **Duplicate keys produce more rows**: 小華 has two member benefits, so one order becomes two rows. If you then add up the order amounts, you count that order twice.

To keep everything on the left, use `LeftJoin`; when nothing matches, the right side is the default value: `null` for reference types, which is why the example writes `m?.Benefit`, and 0 for value types such as `int`. Keys are compared with the type's own equality, so strings are case-sensitive; pass `StringComparer.OrdinalIgnoreCase` to ignore case.

#### `SelectMany`

Each order has a list of items. `Select(o => o.Items)` gives "4 lists"; `SelectMany(o => o.Items)` joins them into one sequence of 5 items. The second parameter, `(o, item) => ...`, lets you keep hold of the outer order; without it, you no longer know who ordered what after flattening. Writing two `from` clauses in query syntax is a `SelectMany`.

#### Writing your own operator

A LINQ operator is just an extension method that takes an `IEnumerable<T>` and returns an `IEnumerable<T>`. `Pairwise` in the example passes each pair of neighbors to `selector` and hands results over one at a time with `yield return`, so it's deferred by nature and chains with the built-in operators (for the basics of `yield`, see [Chapter 5](../../01-get-started/05-loops/README.md); for how it works, see [Chapter 13](../../02-fundamentals/13-iterators-and-collections/README.md)). Things to watch for:

- **Keep argument checks apart from the `yield`.** Calling a method that contains `yield` doesn't run a single line; it starts when the result is walked. `PairwiseLateCheck` does nothing when it receives `null`, and the error turns up much later, far away. `Pairwise` checks first and then calls a separate method that has the `yield`, so it throws on the spot.
- **Walk the source only once.** Use one enumerator from start to end; don't call `Count()` and then `foreach`.
- **Look for a built-in one first.** New methods keep being added; see the list under "C# version notes" below.

#### Performance: avoid unnecessary work first

- **To ask "is there any", use `Any`, not `Count() > 0`**: in the example `Any` has its answer after 11 items, while `Count` reads all 1,000. A `List<T>` or an array already knows its length, so use the `Count` or `Length` property.
- **Filter before you transform**: putting `Where` before `Select` cuts the calculation in the example from 1,000 runs to 10.
- **Don't search a list over and over inside `Where`**: `a.Where(x => list.Contains(x))` searches `list` from the start for every item, which is slow when both are large; build a `HashSet<T>` first, or use `Join` or `Intersect`.
- **For just the largest or smallest item, use `MaxBy` or `MinBy`** instead of sorting and taking `First()`.

All of these mean reading less and calculating less, without making the code harder to read. LINQ itself adds some delegate calls and allocations compared with a hand-written loop. Ordinary programs never notice; if you think it matters, measure before you decide.

### Example code

```csharp
// ===== 1. 執行時機：一筆一筆流過去，或先讀完全部 =====
Console.WriteLine("== 1. 執行時機 ==");
Console.WriteLine("Where + Select（一次處理一筆）：");
foreach (int n in Read(3, 1, 2).Where(n => n != 1).Select(n => n * 10))
{
    Console.WriteLine($"  得到 {n}");
}
Console.WriteLine("OrderBy（要先讀完才能排）：");
foreach (int n in Read(3, 1, 2).OrderBy(n => n))
{
    Console.WriteLine($"  得到 {n}");
}
Console.WriteLine("Take(1)（拿夠就停）：");
Console.WriteLine($"  得到 {string.Join("、", Read(3, 1, 2).Take(1))}");

// ===== 2. 多次列舉：每走訪一次，來源就重讀一次 =====
Console.WriteLine("== 2. 多次列舉 ==");
int reads = 0;
IEnumerable<int> query = CountReads([50, 120, 80]).Where(n => n > 60);
Console.WriteLine($"查詢寫好時，讀了 {reads} 筆");
int count = query.Count();
int sum = query.Sum();
Console.WriteLine($"{count} 筆共 {sum}，來源讀了 {reads} 筆");      // 3 筆讀了兩遍

reads = 0;
List<int> saved = CountReads([50, 120, 80]).Where(n => n > 60).ToList();
Console.WriteLine($"{saved.Count} 筆共 {saved.Sum()}，先 ToList() 只讀了 {reads} 筆");

// ===== 3. IEnumerable 與 IQueryable：變數的型別決定用哪一個 Where =====
Console.WriteLine("== 3. IEnumerable 與 IQueryable ==");
IQueryable<int> table = new[] { 50, 120, 80 }.AsQueryable();   // 用陣列代替資料庫的資料表
IQueryable<int> stillQuery = table.Where(n => n > 60);
IEnumerable<int> asSequence = table;                           // 同一個物件，只換了變數的型別
IEnumerable<int> inMemory = asSequence.Where(n => n > 60);
Console.WriteLine($"IQueryable 的 Where 記下條件：{stillQuery.Expression.ToString().Split(']').Last()}");
Console.WriteLine($"換成 IEnumerable 之後還是查詢嗎？{inMemory is IQueryable}");

// ===== 4. First 與 Single：要「第一個」還是「唯一一個」 =====
Console.WriteLine("== 4. First 與 Single ==");
int[] scores = [70, 95, 95];
Console.WriteLine($"First：{scores.First(s => s > 90)}");
Console.WriteLine($"Single 遇到兩筆：{ErrorOf(() => scores.Single(s => s > 90))}");
Console.WriteLine($"SingleOrDefault 遇到兩筆：{ErrorOf(() => scores.SingleOrDefault(s => s > 90))}");
Console.WriteLine($"First 找不到：{ErrorOf(() => scores.First(s => s > 100))}");
Console.WriteLine($"FirstOrDefault 找不到：{scores.FirstOrDefault(s => s > 100)}");         // 分不出是「沒有」還是「0 分」
Console.WriteLine($"FirstOrDefault 指定預設值：{scores.FirstOrDefault(s => s > 100, -1)}");

// ===== 5. GroupBy：每一組是一個鍵加上它的元素 =====
Console.WriteLine("== 5. GroupBy ==");
List<Order> orders =
[
    new("小明", "台北", ["紅茶", "便當"]),
    new("小華", "台中", ["綠茶"]),
    new("小明", "台北", ["奶茶"]),
    new("阿傑", "台北", ["紅茶"]),
];
foreach (var g in orders.GroupBy(o => (o.City, o.Customer)))   // 兩個欄位一起當鍵
{
    Console.WriteLine($"  {g.Key.City} {g.Key.Customer}：{g.Count()} 張訂單");
}
Console.WriteLine($"CountBy：{string.Join("、", orders.CountBy(o => o.City).Select(p => $"{p.Key} {p.Value}"))}");
ILookup<string, Order> byCity = orders.ToLookup(o => o.City);  // 立刻分好，可以重複查
Console.WriteLine($"ToLookup 查台北 {byCity["台北"].Count()} 張，查高雄 {byCity["高雄"].Count()} 張");

// ===== 6. Join：對不上的會消失，重複的鍵會變多 =====
Console.WriteLine("== 6. Join ==");
List<Member> members = [new("小明", "金卡"), new("小華", "銀卡"), new("小華", "生日券")];
var inner = orders.Join(members, o => o.Customer, m => m.Name, (o, m) => $"{o.Customer}/{m.Benefit}");
Console.WriteLine($"Join：{string.Join("、", inner)}");        // 阿傑不見了，小華變成兩筆
var left = orders.LeftJoin(members, o => o.Customer, m => m.Name, (o, m) => $"{o.Customer}/{m?.Benefit ?? "無"}");
Console.WriteLine($"LeftJoin：{string.Join("、", left)}");

// ===== 7. SelectMany：把「清單裡的清單」攤平 =====
Console.WriteLine("== 7. SelectMany ==");
Console.WriteLine($"Select 得到 {orders.Select(o => o.Items).Count()} 個清單");
Console.WriteLine($"SelectMany 得到 {orders.SelectMany(o => o.Items).Count()} 個品項");
var lines = orders.SelectMany(o => o.Items, (o, item) => $"{o.Customer}的{item}");   // 同時留住外層
Console.WriteLine($"  {string.Join("、", lines)}");

// ===== 8. 自己寫運算子：擴充方法加上 yield return =====
Console.WriteLine("== 8. 自己寫運算子 ==");
int[] temperatures = [20, 23, 22, 27];
Console.WriteLine($"相鄰的差：{string.Join("、", temperatures.Pairwise((a, b) => b - a))}");
Console.WriteLine($"也能接在其他運算子後面：{temperatures.Where(t => t > 20).Pairwise((a, b) => b - a).Max()}");
int[] nothing = null!;
Console.WriteLine($"參數檢查寫在 yield 方法裡：{ErrorOf(() => nothing.PairwiseLateCheck((a, b) => b - a))}");
Console.WriteLine($"檢查和 yield 分開寫：{ErrorOf(() => nothing.Pairwise((a, b) => b - a))}");

// ===== 9. 少做白工：同樣的答案，讀的筆數不同 =====
Console.WriteLine("== 9. 少做白工 ==");
int[] thousand = [.. Enumerable.Range(1, 1_000)];
reads = 0;
_ = CountReads(thousand).Count(n => n > 10) > 0;
Console.WriteLine($"Count(...) > 0：讀了 {reads:N0} 筆");
reads = 0;
_ = CountReads(thousand).Any(n => n > 10);
Console.WriteLine($"Any(...)：讀了 {reads:N0} 筆");

int calls = 0;
_ = thousand.Select(Slow).Where(n => n <= 10).ToList();
Console.WriteLine($"先 Select 再 Where：Slow 執行 {calls:N0} 次");
calls = 0;
_ = thousand.Where(n => n <= 10).Select(Slow).ToList();
Console.WriteLine($"先 Where 再 Select：Slow 執行 {calls:N0} 次");

// ---- 方法定義區 ----

// 每交出一筆就印一行，看得到讀取的順序
static IEnumerable<int> Read(params int[] source)
{
    foreach (int n in source)
    {
        Console.WriteLine($"  讀取 {n}");
        yield return n;
    }
}

IEnumerable<int> CountReads(int[] source)
{
    foreach (int n in source)
    {
        reads++;
        yield return n;
    }
}

int Slow(int n)                                  // 假裝是很花時間的計算
{
    calls++;
    return n;
}

static string ErrorOf<T>(Func<T> action)
{
    try
    {
        action();
        return "沒有例外";
    }
    catch (Exception ex)
    {
        return ex.GetType().Name;
    }
}

// ---- 型別定義區 ----

record Order(string Customer, string City, List<string> Items);
record Member(string Name, string Benefit);

static class SequenceExtensions
{
    extension<T>(IEnumerable<T> source)          // C# 14 的擴充區塊
    {
        // 把相鄰的兩個元素交給 selector：先檢查參數，再交給用 yield 的方法
        public IEnumerable<TResult> Pairwise<TResult>(Func<T, T, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return Iterate(source, selector);
        }

        // 有 yield 的方法，要等到走訪時才會執行第一行，包括參數檢查
        public IEnumerable<TResult> PairwiseLateCheck<TResult>(Func<T, T, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            foreach (TResult result in Iterate(source, selector))
            {
                yield return result;
            }
        }
    }

    private static IEnumerable<TResult> Iterate<T, TResult>(IEnumerable<T> source, Func<T, T, TResult> selector)
    {
        using IEnumerator<T> e = source.GetEnumerator();
        if (!e.MoveNext())
        {
            yield break;                         // 沒有元素就直接結束
        }
        T previous = e.Current;
        while (e.MoveNext())
        {
            yield return selector(previous, e.Current);
            previous = e.Current;
        }
    }
}
```

Output:

```
== 1. 執行時機 ==
Where + Select（一次處理一筆）：
  讀取 3
  得到 30
  讀取 1
  讀取 2
  得到 20
OrderBy（要先讀完才能排）：
  讀取 3
  讀取 1
  讀取 2
  得到 1
  得到 2
  得到 3
Take(1)（拿夠就停）：
  讀取 3
  得到 3
== 2. 多次列舉 ==
查詢寫好時，讀了 0 筆
2 筆共 200，來源讀了 6 筆
2 筆共 200，先 ToList() 只讀了 3 筆
== 3. IEnumerable 與 IQueryable ==
IQueryable 的 Where 記下條件：.Where(n => (n > 60))
換成 IEnumerable 之後還是查詢嗎？False
== 4. First 與 Single ==
First：95
Single 遇到兩筆：InvalidOperationException
SingleOrDefault 遇到兩筆：InvalidOperationException
First 找不到：InvalidOperationException
FirstOrDefault 找不到：0
FirstOrDefault 指定預設值：-1
== 5. GroupBy ==
  台北 小明：2 張訂單
  台中 小華：1 張訂單
  台北 阿傑：1 張訂單
CountBy：台北 3、台中 1
ToLookup 查台北 3 張，查高雄 0 張
== 6. Join ==
Join：小明/金卡、小華/銀卡、小華/生日券、小明/金卡
LeftJoin：小明/金卡、小華/銀卡、小華/生日券、小明/金卡、阿傑/無
== 7. SelectMany ==
Select 得到 4 個清單
SelectMany 得到 5 個品項
  小明的紅茶、小明的便當、小華的綠茶、小明的奶茶、阿傑的紅茶
== 8. 自己寫運算子 ==
相鄰的差：3、-1、5
也能接在其他運算子後面：5
參數檢查寫在 yield 方法裡：沒有例外
檢查和 yield 分開寫：ArgumentNullException
== 9. 少做白工 ==
Count(...) > 0：讀了 1,000 筆
Any(...)：讀了 11 筆
先 Select 再 Where：Slow 執行 1,000 次
先 Where 再 Select：Slow 執行 10 次
```

What the output shows, section by section ("讀取" is a read from the source, "得到" is a result):

- **Section 1**: `Where` + `Select` alternate between reading and producing; `OrderBy` reads 3, 1, 2 before producing 1, 2, 3; `Take(1)` reads only one item.
- **Section 2**: nothing is read when the query is written; `Count()` plus `Sum()` read 6 items; with `ToList()` first, only 3.
- **Section 3**: the `IQueryable` version records `.Where(n => (n > 60))`; after switching to `IEnumerable`, the result is no longer a query (`False`).
- **Section 4**: `First` gives 95; `Single` and `SingleOrDefault` throw on two matches; `First` throws when nothing matches; `FirstOrDefault` gives 0, or -1 when you specify it.
- **Section 5**: the number of orders per city and customer; `CountBy` gives 3 for Taipei and 1 for Taichung; the lookup finds 3 orders for Taipei and 0 for Kaohsiung.
- **Section 6**: `Join` loses 阿傑 and lists 小華 twice; `LeftJoin` keeps 阿傑 with "無" (none).
- **Section 7**: 4 lists become 5 items, each still paired with its customer.
- **Section 8**: the differences between neighbors are 3, -1 and 5; the version with the check inside the `yield` method reports no exception ("沒有例外"), and the other throws `ArgumentNullException`.
- **Section 9**: `Count(...) > 0` reads 1,000 items and `Any(...)` reads 11; `Slow` runs 1,000 times when `Select` comes first and 10 times when `Where` does.

Section 3 uses an array with `AsQueryable()` in place of a database, just to show whether the condition is recorded; its provider still runs everything in memory.

### C# version notes

- **LINQ, extension methods and query syntax (C# 3.0)**: added together; see [Chapter 21](../../03-whats-new/21-csharp-versions-1-to-6/README.md).
- **Iterators with `yield return` (C# 2.0)**: one version earlier than LINQ.
- **Tuples (C# 7.0)**: handy as a grouping key with several fields; see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md).
- **Extension blocks (C# 14)**: `extension<T>(IEnumerable<T> source)` in the example groups the extension members of one receiver; see [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md). The older form is `static IEnumerable<TResult> Pairwise<T, TResult>(this IEnumerable<T> source, ...)`, and both work.

New LINQ methods come with .NET versions, not C# versions:

| .NET version | New methods |
| --- | --- |
| .NET 6 | `Chunk` (split into pieces of a given size), `MinBy`, `MaxBy`, `DistinctBy`, a default value for `FirstOrDefault` |
| .NET 9 | `CountBy`, `AggregateBy`, `Index` (get the position too) |
| .NET 10 | `LeftJoin`, `RightJoin`, `Shuffle`, `Sequence` |
| .NET 11 | `FullJoin`; the `Join` family can omit the result lambda and return tuples |

### Common mistakes

- **Walking the same query several times**: it runs again each time; call `ToList()` first. Analyzer rule CA1851 can find this, but it's off by default.
- **Writing two `OrderBy` calls in a row**: the later one sorts again, and the earlier one is no longer the main order. Use `ThenBy` for the second condition.
- **Changing the source `List<T>` while walking a query on it**: throws `InvalidOperationException`. Call `ToList()` first, then make changes.
- **Using `Max`, `Min` or `Average` on an empty sequence**: non-nullable types such as `int` throw `InvalidOperationException` (`Sum` gives 0). Supply a value with `DefaultIfEmpty`, or check first.
- **Forgetting that `All` is `True` for an empty sequence**: "everyone passed" also holds when there's no one; check `Any()` as well if it matters.
- **Thinking `SingleOrDefault` never throws**: you only get the default for 0 items; 2 or more still throw.
- **Causing side effects in `Select`** (writing files, changing variables): nothing happens if no one walks the query, and it happens twice if someone walks it twice. Use `foreach` for that.

### Sources and further reading

- [Microsoft Learn: Introduction to LINQ queries (immediate and deferred execution, with a table classifying every operator)](https://learn.microsoft.com/dotnet/csharp/linq/get-started/introduction-to-linq-queries)
- [Microsoft Learn: Standard query operators overview](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/)
- [Microsoft Learn: Join operations (including `LeftJoin`)](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/join-operations)
- [Microsoft Learn: Grouping data](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/grouping-data)
- [Microsoft Learn: Projection operations (`Select` and `SelectMany`)](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/projection-operations)
- [Microsoft Learn: How to extend LINQ](https://learn.microsoft.com/dotnet/csharp/linq/how-to-extend-linq)
- [Microsoft Learn: yield statement](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/yield)
- [Microsoft Learn: Enumerable.Single method](https://learn.microsoft.com/dotnet/api/system.linq.enumerable.single)
- [Microsoft Learn: IQueryable&lt;T&gt; interface](https://learn.microsoft.com/dotnet/api/system.linq.iqueryable-1)
- [Microsoft Learn: Client vs. server evaluation in EF Core](https://learn.microsoft.com/ef/core/querying/client-eval)
- [Microsoft Learn: CA1851: Possible multiple enumerations of IEnumerable collection](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1851)
- [Microsoft Learn: CA1827: Do not use Count/LongCount when Any can be used](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1827)

All links were opened and checked on 2026-12-31. Whether EF Core sends a `WHERE`, and the exceptions and results listed under common mistakes, were confirmed by running a scratch project outside the repository with .NET 11 and EF Core 11.0.1 (SQLite). The methods added in each .NET version were confirmed by comparing the official reference packages and compiling against them. This chapter explains performance by counting reads and calls; it doesn't measure time.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 04-linq/25-linq-in-depth
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../24-dictionary-and-linq/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../05-asynchronous-programming/26-async-await/README.md)
