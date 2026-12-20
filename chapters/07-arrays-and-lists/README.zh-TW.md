# 第 7 章：陣列與 List

[English](README.md) ｜ 繁體中文

一個變數只能放一個值，陣列和 List 則能把一整排同類資料放在一起。

### 重點摘要

- 建立陣列，用索引讀寫元素；索引從 0 開始
- 用 `foreach` 走過每一個元素
- `List<T>` 的 `Add`、`Remove`、`RemoveAt`、`Count`、`Contains`
- 陣列和 List 各自適合的時機

### 觀念講解

**比喻：** 陣列像一排固定數量的置物櫃，蓋好就不能加櫃子；List 像可以一直加車廂的火車。置物櫃編號從 0 開始，所以第 1 格是 `[0]`。

|  | 陣列 `int[]` | List `List<int>` |
| --- | --- | --- |
| 長度 | 建立後固定 | 可以增減 |
| 取得數量 | `.Length` | `.Count` |
| 適合 | 數量確定的資料，例如一週七天 | 數量會變的資料，例如購物車 |

這份筆記使用 C# 12 起的「集合運算式」寫法 `[85, 92, 78]`。網路上也會看到舊寫法 `new int[] { 85, 92, 78 }` 或 `new List<string> { ... }`，兩者效果相同。

### 範例程式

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

### 常見錯誤

- **索引超出範圍**：4 個元素的陣列用 `scores[4]` 會丟出 `IndexOutOfRangeException`（List 則是 `ArgumentOutOfRangeException`）。記住「最後一格是長度減一」。
- **`Length` 和 `Count` 搞混**：陣列用 `Length`，List 用 `Count`，打錯時編譯器會直接提示。
- **在 `foreach` 裡刪除元素**：會出錯，道理就像「邊走邊拆樓梯」。
- **編號差一**：使用者看到的編號從 1 開始，程式內部從 0 開始，範例程式裡的 `i + 1` 就是在做這個翻譯。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/07-arrays-and-lists
dotnet run
```

---

[← 上一章](../06-methods/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../08-classes-and-objects/README.zh-TW.md)
