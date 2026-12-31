# Chapter 6: Arrays and List

English ｜ [繁體中文](README.zh-TW.md)

A variable holds just one value; arrays and Lists keep a whole row of the same kind of data together.

### At a glance

- Creating an array and reading/writing elements by index; indexes start at 0
- Visiting every element with `foreach`
- `Add`, `Remove`, `RemoveAt`, `Count` and `Contains` on `List<T>`
- When an array fits and when a List fits
- Writing your own generic method: `<T>` lets the same code work with any type

### Concepts

**Analogy:** an array is a row with a fixed number of lockers; once built, you can't add more. A List is a train you can keep adding carriages to. Locker numbers start at 0, so the first locker is `[0]`.

|  | Array `int[]` | List `List<int>` |
| --- | --- | --- |
| Length | fixed once created | can grow and shrink |
| Get the count | `.Length` | `.Count` |
| Good for | a known amount of data, e.g. the seven days of a week | data whose amount changes, e.g. a shopping cart |

These notes use the "collection expression" syntax `[85, 92, 78]` available since C# 12. Online you will also see the older `new int[] { 85, 92, 78 }` or `new List<string> { ... }`; they do the same thing.

**Generics:** the `<...>` in `List<int>` and `List<string>` is a type parameter. The one `List<T>` class becomes a list of whatever type you put in, and it is type-safe: a `List<int>` won't accept a string. You can write generic methods too, such as `LastOf<T>` in the example: add `<T>` after the method name, use `T` for the parameter and the return value, and the compiler infers from the argument whether `T` is `int` or `string`. When `T` must support certain operations, add a `where T : ...` constraint; see [Chapter 27](../../07-advanced-topics/27-generics-in-depth/README.md).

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

// 自己寫泛型方法：<T> 是型別參數，呼叫時才決定是哪一種型別
Console.WriteLine($"最後一位：{LastOf(scores)}，最後一種水果：{LastOf(fruits)}");

T LastOf<T>(IReadOnlyList<T> items) => items[items.Count - 1];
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

Indices and ranges are in [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md); collection expressions, `params` collections and the C# 15 collection expression arguments are in [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Index out of range**: using `scores[4]` on a 4-element array throws `IndexOutOfRangeException` (for a List it's `ArgumentOutOfRangeException`). Remember: "the last slot is length minus one".
- **Mixing up `Length` and `Count`**: arrays use `Length`, Lists use `Count`; the compiler tells you right away when you get it wrong.
- **Removing elements inside `foreach`**: this fails, for the same reason "you can't take apart the staircase while walking on it".
- **Off by one in numbering**: numbers shown to users start at 1, while the program counts from 0. The `i + 1` in the example code does exactly this translation.
- **Using something `T` might not have**: writing `item + 1` (CS0019) or `item.Length` (CS1061) inside a generic method doesn't compile, because `T` could be any type. Add a `where` constraint when you need it.

### Sources and further reading

- [Microsoft Learn: Arrays](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/arrays)
- [Microsoft Learn: List&lt;T&gt; class](https://learn.microsoft.com/dotnet/api/system.collections.generic.list-1)
- [Microsoft Learn: Iteration statements (including foreach)](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/iteration-statements)
- [Microsoft Learn: Selecting a collection class](https://learn.microsoft.com/dotnet/standard/collections/selecting-a-collection-class)
- [Microsoft Learn: Generic types and methods](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/generics)
- [Microsoft Learn: Generic methods](https://learn.microsoft.com/dotnet/csharp/programming-guide/generics/generic-methods)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 01-get-started/06-arrays-and-lists
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../05-loops/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../02-fundamentals/07-classes-and-objects/README.md)
