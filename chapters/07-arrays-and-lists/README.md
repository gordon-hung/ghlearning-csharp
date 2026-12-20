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

### Common mistakes

- **Index out of range**: using `scores[4]` on a 4-element array throws `IndexOutOfRangeException` (for a List it's `ArgumentOutOfRangeException`). Remember: "the last slot is length minus one".
- **Mixing up `Length` and `Count`**: arrays use `Length`, Lists use `Count`; the compiler tells you right away when you get it wrong.
- **Removing elements inside `foreach`**: this fails, for the same reason "you can't take apart the staircase while walking on it".
- **Off by one in numbering**: numbers shown to users start at 1, while the program counts from 0. The `i + 1` in the example code does exactly this translation.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/07-arrays-and-lists
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../06-methods/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../08-classes-and-objects/README.md)
