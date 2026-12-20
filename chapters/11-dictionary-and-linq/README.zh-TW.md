# 第 11 章：Dictionary 與 LINQ 入門

[English](README.md) ｜ 繁體中文

Dictionary 用「名字」找資料，LINQ 用一句話對整個集合做篩選、排序、統計。這兩個工具在後端專案幾乎天天用。

### 重點摘要

- 建立 Dictionary，用鍵新增、修改、查詢值
- 用 `TryGetValue`、`ContainsKey` 安全地查詢
- LINQ 的 `Where`、`Select`、`OrderBy`、`Count`、`Average`、`Max`
- 箭頭函式（Lambda）`s => s >= 60` 的讀法

### 觀念講解

**Dictionary 的比喻：** 字典或電話簿。List 要用「第幾個」找資料，Dictionary 可以直接用「名字」找：查「蘋果」就拿到庫存 10。同一個鍵不能重複。

**LINQ 的比喻：** 對助理說「幫我把及格的分數挑出來，由高到低排好」。你只說要什麼，不用自己寫迴圈一筆筆檢查。

**Lambda `s => s >= 60`：** 念成「對每一個 s，問它是否大於等於 60」。箭頭左邊是「每一個元素叫什麼」，右邊是「要對它做什麼」。

| LINQ 方法 | 做什麼 | 例子 |
| --- | --- | --- |
| `Where` | 篩選 | `scores.Where(s => s >= 60)` |
| `Select` | 每個元素換成另一個值 | `scores.Select(s => s + 10)` |
| `OrderBy` / `OrderByDescending` | 小到大 / 大到小排序 | `scores.OrderByDescending(s => s)` |
| `Count`、`Sum`、`Average`、`Max` | 統計 | `scores.Count(s => s < 60)` |
| `First` | 取第一個 | `sorted.First()` |

### 範例程式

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

LINQ 部分的輸出：及格 100, 92, 85, 77；平均 75.7；最高 100，不及格 2 人。可以先用第 7 章的 `foreach` 寫法自己算一次平均，再對照 `scores.Average()`，就能感受到 LINQ 省下多少程式碼。

### C# 版本小知識

這一章用到的東西，幾乎每個都對應到一個 C# 版本：

| 寫法 | 加入版本 |
| --- | --- |
| `Dictionary<TKey, TValue>`、`List<T>` 等泛型 | C# 2.0 |
| LINQ、Lambda `s => s >= 60`、擴充方法、匿名型別 | C# 3.0 |
| 索引初始設定式 `["蘋果"] = 10` | C# 6.0 |
| `TryGetValue("香蕉", out int bananas)`：在呼叫處宣告 `out` 變數 | C# 7.0 |
| `Dictionary<string, int> stock = new()`：目標型別 `new` | C# 9 |
| 擴充成員（擴充屬性、靜態擴充成員） | C# 14 |
| 擴充索引器 | C# 15 |

**LINQ 有兩種寫法（C# 3.0）**：範例程式用的是方法語法；另一種是長得像 SQL 的查詢語法，結果相同：

```csharp
var passedQuery = from s in scores
                  where s >= 60
                  orderby s descending
                  select s;
var passedMethod = scores.Where(s => s >= 60).OrderByDescending(s => s);
```

`Where`、`Select` 這些方法本身就是「擴充方法」。C# 14 再加入擴充成員，除了方法，也能替現有型別加上屬性，例如 `empty.IsEmpty`。範例見 [第 15 章](../15-csharp-versions-1-to-6/README.zh-TW.md) 和 [第 17 章](../17-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **查不存在的鍵**：`stock["西瓜"]` 會丟出 `KeyNotFoundException`。不確定有沒有時，用 `TryGetValue` 或先 `ContainsKey`。
- **重複 `Add` 同一個鍵**：`stock.Add("蘋果", 1)` 在蘋果已存在時會出錯；用 `stock["蘋果"] = 1` 則是覆蓋。
- **忘了 LINQ 結果不是 List**：直接 `Console.WriteLine(passed)` 會印出一串型別名稱。用 `string.Join` 或 `.ToList()`。
- **多條執行緒共用同一個 Dictionary**：`Dictionary` 只在大家都只讀時安全。有多條執行緒要寫入時，見[進階篇 第 1 篇：Dictionary 與 ConcurrentDictionary](../../advanced/01-dictionary-vs-concurrent-dictionary/README.zh-TW.md)。
- **補充：** 入門先掌握上表五種就夠，`GroupBy` 會在第 14 章的記帳本用到。

### 資料來源與延伸閱讀

- [Microsoft Learn：Dictionary&lt;TKey,TValue&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.generic.dictionary-2)
- [Microsoft Learn：語言整合查詢（LINQ）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/)
- [Microsoft Learn：標準查詢運算子概觀](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/)
- [Microsoft Learn：Lambda 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/lambda-expressions)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/11-dictionary-and-linq
dotnet run
```

---

[← 上一章](../10-inheritance-and-interfaces/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../12-exception-handling/README.zh-TW.md)
