# Chapter 20: Introduction to Dictionary and LINQ

English ｜ [繁體中文](README.zh-TW.md)

A Dictionary finds data by "name", and LINQ filters, sorts and summarizes a whole collection in one sentence. Back-end projects use both almost every day.

### At a glance

- Creating a Dictionary and adding, changing and looking up values by key
- Safe lookups with `TryGetValue` and `ContainsKey`
- The LINQ methods `Where`, `Select`, `OrderBy`, `Count`, `Average` and `Max`
- How to read arrow functions (lambdas) such as `s => s >= 60`
- Deferred execution: a LINQ query only runs when you walk through it, and `ToList()` runs it right away
- `GroupBy` for grouping, and `join` for pairing two collections on a matching key

### Concepts

**Dictionary analogy:** a dictionary or a phone book. A List finds data by "which position"; a Dictionary finds it directly by "name": look up "蘋果" (apple) and you get a stock of 10. The same key can't appear twice.

**LINQ analogy:** telling an assistant "pick out the passing scores and sort them from highest to lowest". You only say what you want; you don't write a loop to check each one yourself.

**Lambda `s => s >= 60`:** read it as "for each s, ask whether it is at least 60". The left of the arrow is "what each element is called"; the right is "what to do with it". [Chapter 25](../../06-csharp-concepts/25-delegates-and-events/README.md) covers the types behind lambdas (`Func`, `Action`) and the traps of capturing outside variables.

| LINQ method | What it does | Example |
| --- | --- | --- |
| `Where` | filter | `scores.Where(s => s >= 60)` |
| `Select` | turn each element into another value | `scores.Select(s => s + 10)` |
| `OrderBy` / `OrderByDescending` | sort ascending / descending | `scores.OrderByDescending(s => s)` |
| `Count`, `Sum`, `Average`, `Max` | statistics | `scores.Count(s => s < 60)` |
| `First` | take the first element | `sorted.First()` |

**Deferred execution:** `scores.Where(...)` doesn't return a finished result but a "recipe" that runs only when `foreach` or `string.Join` actually walks through it, and it runs again every time you walk through it. So items added to the list after the query is written are included when it runs. To pin the result down, call `ToList()` (or `ToArray()`), which runs the query immediately and stores a snapshot. Methods that return a single value, such as `Count()`, `Average()` and `Max()`, also run immediately. Analogy: an order written down at a restaurant; the kitchen only starts cooking when you say "serve it".

**Grouping and pairing:**

- **`GroupBy`**: splits the elements into groups by some value. Each group has a `Key` (what it was grouped by) and its elements, often followed by `Count()` or `Sum()` for subtotals.
- **`join`**: when two collections each have a field that matches up (the customer name in the example), you can pair them. Queries over several collections like this read better in query syntax (`from ... join ... on ... equals ... select ...`) than in method syntax. Grouping in query syntax is written `group sale by sale.Category`.

The example declares its data types in one line with `record Sale(...)`; records are introduced in [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md).

### Example code

```csharp
// Dictionary：用「鍵」查「值」，像電話簿
Dictionary<string, int> stock = new()
{
    ["蘋果"] = 10,
    ["香蕉"] = 5
};
stock["芒果"] = 8;        // 新增
stock["蘋果"] -= 3;       // 修改

if (stock.TryGetValue("香蕉", out int bananas))
{
    Console.WriteLine($"香蕉還有 {bananas} 根");
}
Console.WriteLine($"有賣西瓜嗎？{stock.ContainsKey("西瓜")}");

foreach (var item in stock)
{
    Console.WriteLine($"{item.Key}：{item.Value}");
}

// LINQ：用一句話對集合做篩選、排序、統計
List<int> scores = [85, 42, 92, 58, 77, 100];
var passed = scores.Where(s => s >= 60).OrderByDescending(s => s);
Console.WriteLine($"及格的分數（高到低）：{string.Join(", ", passed)}");
Console.WriteLine($"平均：{scores.Average():F1}");
Console.WriteLine($"最高：{scores.Max()}，不及格人數：{scores.Count(s => s < 60)}");
var curved = scores.Select(s => Math.Min(s + 10, 100));
Console.WriteLine($"每人加 10 分（上限 100）：{string.Join(", ", curved)}");

// 延遲執行：查詢只是先寫好的「做法」，真正走訪時才去算
List<int> numbers = [1, 2, 3];
var bigOnes = numbers.Where(n => n > 1);              // 這時還沒有篩選
numbers.Add(4);                                       // 查詢寫好之後才加進去
Console.WriteLine($"大於 1：{string.Join(", ", bigOnes)}");    // 2, 3, 4：後加的 4 也在
var snapshot = numbers.Where(n => n > 1).ToList();   // ToList() 立刻算好，存成一份 List
numbers.Add(5);
Console.WriteLine($"快照：{string.Join(", ", snapshot)}");     // 2, 3, 4：之後加的 5 不在

// GroupBy：依某個值分組
List<Sale> sales =
[
    new Sale("小明", "飲料", 50),
    new Sale("小華", "便當", 120),
    new Sale("小明", "便當", 100),
    new Sale("小美", "飲料", 45),
    new Sale("阿傑", "飲料", 30),
];
foreach (var category in sales.GroupBy(s => s.Category))
{
    Console.WriteLine($"{category.Key}：{category.Count()} 筆，共 {category.Sum(s => s.Amount)} 元");
}

// Join：用相同的鍵把兩個集合配對起來（這裡用查詢語法，比較好讀）
List<Member> members =
[
    new Member("小明", "台北"),
    new Member("小華", "台中"),
    new Member("小美", "高雄"),
];
var withCity = from sale in sales
               join member in members on sale.Customer equals member.Name
               select $"{member.City} 的 {sale.Customer} 買了{sale.Category}";
foreach (string line in withCity)
{
    Console.WriteLine(line);
}

record Sale(string Customer, string Category, int Amount);
record Member(string Name, string City);
```

Output of the LINQ part: passing scores 100, 92, 85, 77; average 75.7; highest 100, 2 below 60. The deferred execution part prints "大於 1：2, 3, 4" (greater than 1) and "快照：2, 3, 4" (snapshot); grouping prints "飲料：3 筆，共 125 元" (drinks: 3 sales, 125 in total) and "便當：2 筆，共 220 元" (lunch boxes: 2 sales, 220 in total); the join prints four lines, and 阿傑 doesn't appear because he isn't in the member list. Try calculating the average yourself with the `foreach` approach from Chapter 6 first, then compare it with `scores.Average()` to see how much code LINQ saves.

### C# version notes

Almost everything used in this chapter maps to a C# version:

| Syntax | Added in |
| --- | --- |
| Generics such as `Dictionary<TKey, TValue>` and `List<T>` | C# 2.0 |
| LINQ, lambdas `s => s >= 60`, extension methods, anonymous types | C# 3.0 |
| Index initializers `["蘋果"] = 10` | C# 6.0 |
| `TryGetValue("香蕉", out int bananas)`: declaring the `out` variable at the call | C# 7.0 |
| `Dictionary<string, int> stock = new()`: target-typed `new`; `record Sale(...)` | C# 9 |
| Extension members (extension properties, static extension members) | C# 14 |
| Extension indexers | C# 15 |

**LINQ has two syntaxes (C# 3.0)**: the example code uses method syntax; the other is a SQL-like query syntax with the same result:

```csharp
var passedQuery = from s in scores
                  where s >= 60
                  orderby s descending
                  select s;
var passedMethod = scores.Where(s => s >= 60).OrderByDescending(s => s);
```

Methods such as `Where` and `Select` are themselves "extension methods". C# 14 adds extension members, so besides methods you can also add properties to existing types, such as `empty.IsEmpty`. Examples are in [Chapter 17](../../03-whats-new/17-csharp-versions-1-to-6/README.md) and [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Looking up a missing key**: `stock["西瓜"]` throws `KeyNotFoundException`. When unsure whether a key exists, use `TryGetValue` or check `ContainsKey` first.
- **Calling `Add` twice with the same key**: `stock.Add("蘋果", 1)` fails when the key already exists; `stock["蘋果"] = 1` overwrites instead.
- **Forgetting that a LINQ result is not a List**: `Console.WriteLine(passed)` prints a type name. Use `string.Join` or `.ToList()`.
- **Sharing a Dictionary between threads**: a `Dictionary` is only safe for concurrent reads. When several threads write to it, see [Chapter 33: Dictionary vs ConcurrentDictionary](../../07-advanced-topics/33-dictionary-vs-concurrent-dictionary/README.md).
- **Note:** the five kinds in the table above plus `GroupBy` are enough to start with. For when queries run, `Single`, `SelectMany` and writing your own operators, see [Chapter 21](../21-linq-in-depth/README.md).
- **Thinking a query is done once it's written**: a deferred query runs again every time you walk through it, so its result changes when the source changes. When you need a fixed result, or use the same query many times, call `ToList()` first. [Chapter 21](../21-linq-in-depth/README.md) counts how many times the source is really read.
- **Expecting `join` to keep everything**: `join` keeps only the items that match on both sides (an inner join). 阿傑 in the example has no member record, so he doesn't appear in the result. Use `LeftJoin` to keep him; see [Chapter 21](../21-linq-in-depth/README.md).
- **Assuming LINQ against a database works like LINQ against a `List`**: when querying a database (with EF Core, for example), the lambda becomes an expression tree that is then translated into SQL, and not every method can be translated. See [Chapter 29: Expression trees](../../07-advanced-topics/29-expression-trees/README.md) and [Chapter 38](../../07-advanced-topics/38-ef-core/README.md).

### Sources and further reading

- [Microsoft Learn: Dictionary&lt;TKey,TValue&gt; class](https://learn.microsoft.com/dotnet/api/system.collections.generic.dictionary-2)
- [Microsoft Learn: Language Integrated Query (LINQ)](https://learn.microsoft.com/dotnet/csharp/linq/)
- [Microsoft Learn: Standard query operators overview](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/)
- [Microsoft Learn: Lambda expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/lambda-expressions)
- [Microsoft Learn: Introduction to LINQ queries (including deferred execution)](https://learn.microsoft.com/dotnet/csharp/linq/get-started/introduction-to-linq-queries)
- [Microsoft Learn: Query expression basics](https://learn.microsoft.com/dotnet/csharp/linq/get-started/query-expression-basics)
- [Microsoft Learn: Grouping data](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/grouping-data)
- [Microsoft Learn: Join operations](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/join-operations)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 04-linq/20-dictionary-and-linq
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../../03-whats-new/19-csharp-versions-11-to-15/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../21-linq-in-depth/README.md)
