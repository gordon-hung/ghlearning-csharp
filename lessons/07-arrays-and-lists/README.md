# 第 7 課：陣列與 List

**Lesson 7: Arrays and List**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

一個變數只能放一個值，陣列和 List 則能把一整排同類資料放在一起。

### 本課目標

- 建立陣列，用索引讀寫元素，並說出索引從 0 開始
- 用 `foreach` 走過每一個元素
- 使用 `List<T>` 的 `Add`、`Remove`、`RemoveAt`、`Count`、`Contains`
- 說出陣列和 List 該在什麼時候用

### 講解重點

**比喻：** 陣列像一排固定數量的置物櫃，蓋好就不能加櫃子；List 像可以一直加車廂的火車。置物櫃編號從 0 開始，所以第 1 格是 `[0]`。

|  | 陣列 `int[]` | List `List<int>` |
| --- | --- | --- |
| 長度 | 建立後固定 | 可以增減 |
| 取得數量 | `.Length` | `.Count` |
| 適合 | 數量確定的資料，例如一週七天 | 數量會變的資料，例如購物車 |

本講義使用 C# 12 起的「集合運算式」寫法 `[85, 92, 78]`。學生在網路上也會看到舊寫法 `new int[] { 85, 92, 78 }` 或 `new List<string> { ... }`，兩者效果相同。

### 示範程式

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

### 常見錯誤與教學提醒

- **索引超出範圍**：4 個元素的陣列用 `scores[4]` 會丟出 `IndexOutOfRangeException`（List 則是 `ArgumentOutOfRangeException`）。請學生大聲念「最後一格是長度減一」。
- **`Length` 和 `Count` 搞混**：陣列用 `Length`，List 用 `Count`，打錯時編譯器會直接提示。
- **在 `foreach` 裡刪除元素**：會出錯。若有學生嘗試，正好說明「邊走邊拆樓梯」的道理。
- 使用者看到的編號從 1 開始，程式內部從 0 開始，示範程式裡的 `i + 1` 就是在做這個翻譯，值得停下來講。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/07-arrays-and-lists
dotnet run
```

## English

A variable holds just one value; arrays and Lists keep a whole row of the same kind of data together.

### Lesson goals

- Create an array, read and write elements by index, and state that indexes start at 0
- Visit every element with `foreach`
- Use `Add`, `Remove`, `RemoveAt`, `Count` and `Contains` on `List<T>`
- Say when to use an array and when to use a List

### Key ideas

**Analogy:** an array is a row with a fixed number of lockers; once built, you can't add more. A List is a train you can keep adding carriages to. Locker numbers start at 0, so the first locker is `[0]`.

|  | Array `int[]` | List `List<int>` |
| --- | --- | --- |
| Length | fixed once created | can grow and shrink |
| Get the count | `.Length` | `.Count` |
| Good for | a known amount of data, e.g. the seven days of a week | data whose amount changes, e.g. a shopping cart |

This handout uses the "collection expression" syntax `[85, 92, 78]` available since C# 12. Online, students will also see the older `new int[] { 85, 92, 78 }` or `new List<string> { ... }`; they do the same thing.

### Demo code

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

### Common mistakes and teaching tips

- **Index out of range**: using `scores[4]` on a 4-element array throws `IndexOutOfRangeException` (for a List it's `ArgumentOutOfRangeException`). Have students say out loud: "the last slot is length minus one".
- **Mixing up `Length` and `Count`**: arrays use `Length`, Lists use `Count`; the compiler tells you right away when you get it wrong.
- **Removing elements inside `foreach`**: this fails. If a student tries it, it's the perfect moment to explain "you can't take apart the staircase while walking on it".
- Numbers shown to users start at 1, while the program counts from 0. The `i + 1` in the demo code does exactly this translation; it's worth stopping to explain.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/07-arrays-and-lists
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 6 課 / Lesson 6](../06-methods/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 8 課 / Lesson 8 →](../08-classes-and-objects/README.md)
