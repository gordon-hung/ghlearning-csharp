# 第 6 章：陣列與 List

[English](README.md) ｜ 繁體中文

一個變數只能放一個值，陣列和 List 則能把一整排同類資料放在一起。

### 重點摘要

- 建立陣列，用索引讀寫元素；索引從 0 開始
- 用 `foreach` 走過每一個元素
- `List<T>` 的 `Add`、`Remove`、`RemoveAt`、`Count`、`Contains`
- 陣列和 List 各自適合的時機
- 自己寫泛型方法：`<T>` 讓同一段程式適用各種型別

### 觀念講解

**比喻：** 陣列像一排固定數量的置物櫃，蓋好就不能加櫃子；List 像可以一直加車廂的火車。置物櫃編號從 0 開始，所以第 1 格是 `[0]`。

|  | 陣列 `int[]` | List `List<int>` |
| --- | --- | --- |
| 長度 | 建立後固定 | 可以增減 |
| 取得數量 | `.Length` | `.Count` |
| 適合 | 數量確定的資料，例如一週七天 | 數量會變的資料，例如購物車 |

這份筆記使用 C# 12 起的「集合運算式」寫法 `[85, 92, 78]`。網路上也會看到舊寫法 `new int[] { 85, 92, 78 }` 或 `new List<string> { ... }`，兩者效果相同。

**泛型：** `List<int>`、`List<string>` 裡的 `<...>` 是型別參數。同一個 `List<T>` 類別，放進什麼型別就成為那種型別的清單，而且型別安全：`List<int>` 放不進字串。自己也能寫泛型方法，例如範例裡的 `LastOf<T>`：方法名稱後面加 `<T>`，參數和回傳值都用 `T`，呼叫時編譯器會從引數推斷 `T` 是 `int` 還是 `string`。需要限制 `T` 一定要具備某些能力時，可以加上 `where T : ...` 條件約束，見[第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)。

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

// 自己寫泛型方法：<T> 是型別參數，呼叫時才決定是哪一種型別
Console.WriteLine($"最後一位：{LastOf(scores)}，最後一種水果：{LastOf(fruits)}");

T LastOf<T>(IReadOnlyList<T> items) => items[items.Count - 1];
```

### C# 版本小知識

| 寫法 | 加入版本 | 說明 |
| --- | --- | --- |
| `List<T>` 等泛型集合 | C# 2.0 | C# 1 只有不分型別的 `ArrayList` |
| 集合初始設定式 `new List<string> { "蘋果" }` | C# 3.0 | 建立時順便放元素 |
| 索引 `^1`、範圍 `0..5` | C# 8 | `week[^1]` 是最後一個，`week[0..5]` 取前五個 |
| 集合運算式 `[85, 92]`、展開 `..` | C# 12 | 範例程式用的就是這個寫法 |
| `params` 集合 | C# 13 | `params` 不再限定陣列，也能用 `List<int>` 等 |
| 集合運算式引數 `with(...)` | C# 15 | 在 `[...]` 裡指定容量、比較子 |

展開 `..` 可以把幾個集合接在一起：

```csharp
int[] first = [1, 2];
int[] second = [3, 4];
List<int> all = [.. first, .. second, 5];
```

索引與範圍見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)，集合運算式、`params` 集合與 C# 15 的集合運算式引數見 [第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **索引超出範圍**：4 個元素的陣列用 `scores[4]` 會丟出 `IndexOutOfRangeException`（List 則是 `ArgumentOutOfRangeException`）。記住「最後一格是長度減一」。
- **`Length` 和 `Count` 搞混**：陣列用 `Length`，List 用 `Count`，打錯時編譯器會直接提示。
- **在 `foreach` 裡刪除元素**：會出錯，道理就像「邊走邊拆樓梯」。
- **編號差一**：使用者看到的編號從 1 開始，程式內部從 0 開始，範例程式裡的 `i + 1` 就是在做這個翻譯。
- **對 `T` 用它不一定有的功能**：在泛型方法裡寫 `item + 1`（CS0019）或 `item.Length`（CS1061）會編譯失敗，因為 `T` 可能是任何型別。需要時加上 `where` 條件約束。

### 資料來源與延伸閱讀

- [Microsoft Learn：陣列](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/arrays)
- [Microsoft Learn：List&lt;T&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.generic.list-1)
- [Microsoft Learn：反覆項目陳述式（含 foreach）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/iteration-statements)
- [Microsoft Learn：選擇集合類別](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/selecting-a-collection-class)
- [Microsoft Learn：泛型型別和方法](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/generics)
- [Microsoft Learn：泛型方法](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/generics/generic-methods)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 01-get-started/06-arrays-and-lists
dotnet run
```

---

[← 上一章](../05-loops/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)
