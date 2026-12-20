# Chapter 7: Arrays and List

English ｜ [繁體中文](README.zh-TW.md)

A variable holds just one value; arrays and Lists keep a whole row of the same kind of data together.

### At a glance

- Creating an array and reading/writing elements by index; indexes start at 0
- Visiting every element with `foreach`
- `Add`, `Remove`, `RemoveAt`, `Count` and `Contains` on `List<T>`
- When an array fits and when a List fits

### Concepts

**Analogy:** an array is a row with a fixed number of lockers; once built, you can't add more. A List is a train you can keep adding carriages to. Locker numbers start at 0, so the first locker is `[0]`.

|  | Array `int[]` | List `List<int>` |
| --- | --- | --- |
| Length | fixed once created | can grow and shrink |
| Get the count | `.Length` | `.Count` |
| Good for | a known amount of data, e.g. the seven days of a week | data whose amount changes, e.g. a shopping cart |

These notes use the "collection expression" syntax `[85, 92, 78]` available since C# 12. Online you will also see the older `new int[] { 85, 92, 78 }` or `new List<string> { ... }`; they do the same thing.

### Example code

```csharp
// 陣列：長度固定
int[] scores = [85, 92, 78, 64];
Console.WriteLine($"第一位：{scores[0]}");      // 索引從 0 開始
Console.WriteLine($"共 {scores.Length} 位");
scores[3] = 70;                                 // 修改第四位

foreach (int s in scores)
{
    Console.Write($"{s} ");
}
Console.WriteLine();

// List：長度可以變
List<string> fruits = ["蘋果", "香蕉"];
fruits.Add("芒果");
fruits.Remove("香蕉");
Console.WriteLine($"共 {fruits.Count} 種水果");
Console.WriteLine($"有芒果嗎？{fruits.Contains("芒果")}");

for (int i = 0; i < fruits.Count; i++)
{
    Console.WriteLine($"{i + 1}. {fruits[i]}");
}
```

### C# version notes

| Syntax | Added in | Notes |
| --- | --- | --- |
| Generic collections such as `List<T>` | C# 2.0 | C# 1 only had the untyped `ArrayList` |
| Collection initializers `new List<string> { "蘋果" }` | C# 3.0 | add elements while creating |
| Indices `^1`, ranges `0..5` | C# 8 | `week[^1]` is the last element, `week[0..5]` the first five |
| Collection expressions `[85, 92]`, spread `..` | C# 12 | the syntax used in the example code |
| `params` collections | C# 13 | `params` is no longer limited to arrays; `List<int>` and others work |
| Collection expression arguments `with(...)` | C# 15 | set the capacity or a comparer inside `[...]` |

The spread `..` joins several collections together:

```csharp
int[] first = [1, 2];
int[] second = [3, 4];
List<int> all = [.. first, .. second, 5];
```

Indices and ranges are in [Chapter 16](../16-csharp-versions-7-to-10/README.md); collection expressions, `params` collections and the C# 15 collection expression arguments are in [Chapter 17](../17-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Index out of range**: using `scores[4]` on a 4-element array throws `IndexOutOfRangeException` (for a List it's `ArgumentOutOfRangeException`). Remember: "the last slot is length minus one".
- **Mixing up `Length` and `Count`**: arrays use `Length`, Lists use `Count`; the compiler tells you right away when you get it wrong.
- **Removing elements inside `foreach`**: this fails, for the same reason "you can't take apart the staircase while walking on it".
- **Off by one in numbering**: numbers shown to users start at 1, while the program counts from 0. The `i + 1` in the example code does exactly this translation.

### Sources and further reading

- [Microsoft Learn: Arrays](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/arrays)
- [Microsoft Learn: List&lt;T&gt; class](https://learn.microsoft.com/dotnet/api/system.collections.generic.list-1)
- [Microsoft Learn: Iteration statements (including foreach)](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/iteration-statements)
- [Microsoft Learn: Selecting a collection class](https://learn.microsoft.com/dotnet/standard/collections/selecting-a-collection-class)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/07-arrays-and-lists
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../06-methods/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../08-classes-and-objects/README.md)
