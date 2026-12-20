# Chapter 11: Introduction to Dictionary and LINQ

English ｜ [繁體中文](README.zh-TW.md)

A Dictionary finds data by "name", and LINQ filters, sorts and summarizes a whole collection in one sentence. Back-end projects use both almost every day.

### At a glance

- Creating a Dictionary and adding, changing and looking up values by key
- Safe lookups with `TryGetValue` and `ContainsKey`
- The LINQ methods `Where`, `Select`, `OrderBy`, `Count`, `Average` and `Max`
- How to read arrow functions (lambdas) such as `s => s >= 60`

### Concepts

**Dictionary analogy:** a dictionary or a phone book. A List finds data by "which position"; a Dictionary finds it directly by "name": look up "蘋果" (apple) and you get a stock of 10. The same key can't appear twice.

**LINQ analogy:** telling an assistant "pick out the passing scores and sort them from highest to lowest". You only say what you want; you don't write a loop to check each one yourself.

**Lambda `s => s >= 60`:** read it as "for each s, ask whether it is at least 60". The left of the arrow is "what each element is called"; the right is "what to do with it".

| LINQ method | What it does | Example |
| --- | --- | --- |
| `Where` | filter | `scores.Where(s => s >= 60)` |
| `Select` | turn each element into another value | `scores.Select(s => s + 10)` |
| `OrderBy` / `OrderByDescending` | sort ascending / descending | `scores.OrderByDescending(s => s)` |
| `Count`, `Sum`, `Average`, `Max` | statistics | `scores.Count(s => s < 60)` |
| `First` | take the first element | `sorted.First()` |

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
```

Output of the LINQ part: passing scores 100, 92, 85, 77; average 75.7; highest 100, 2 below 60. Try calculating the average yourself with the `foreach` approach from Chapter 7 first, then compare it with `scores.Average()` to see how much code LINQ saves.

### C# version notes

Almost everything used in this chapter maps to a C# version:

| Syntax | Added in |
| --- | --- |
| Generics such as `Dictionary<TKey, TValue>` and `List<T>` | C# 2.0 |
| LINQ, lambdas `s => s >= 60`, extension methods, anonymous types | C# 3.0 |
| Index initializers `["蘋果"] = 10` | C# 6.0 |
| `TryGetValue("香蕉", out int bananas)`: declaring the `out` variable at the call | C# 7.0 |
| `Dictionary<string, int> stock = new()`: target-typed `new` | C# 9 |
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

Methods such as `Where` and `Select` are themselves "extension methods". C# 14 adds extension members, so besides methods you can also add properties to existing types, such as `empty.IsEmpty`. Examples are in [Chapter 15](../15-csharp-versions-1-to-6/README.md) and [Chapter 17](../17-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Looking up a missing key**: `stock["西瓜"]` throws `KeyNotFoundException`. When unsure whether a key exists, use `TryGetValue` or check `ContainsKey` first.
- **Calling `Add` twice with the same key**: `stock.Add("蘋果", 1)` fails when the key already exists; `stock["蘋果"] = 1` overwrites instead.
- **Forgetting that a LINQ result is not a List**: `Console.WriteLine(passed)` prints a type name. Use `string.Join` or `.ToList()`.
- **Sharing a Dictionary between threads**: a `Dictionary` is only safe for concurrent reads. When several threads write to it, see [Advanced 1: Dictionary vs ConcurrentDictionary](../../advanced/01-dictionary-vs-concurrent-dictionary/README.md).
- **Note:** the five kinds in the table above are enough to start with; `GroupBy` shows up in the Chapter 14 ledger.

### Sources and further reading

- [Microsoft Learn: Dictionary&lt;TKey,TValue&gt; class](https://learn.microsoft.com/dotnet/api/system.collections.generic.dictionary-2)
- [Microsoft Learn: Language Integrated Query (LINQ)](https://learn.microsoft.com/dotnet/csharp/linq/)
- [Microsoft Learn: Standard query operators overview](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/)
- [Microsoft Learn: Lambda expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/lambda-expressions)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/11-dictionary-and-linq
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../10-inheritance-and-interfaces/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../12-exception-handling/README.md)
