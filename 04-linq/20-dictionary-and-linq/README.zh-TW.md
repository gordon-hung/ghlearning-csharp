# 第 20 章：Dictionary 與 LINQ 入門

[English](README.md) ｜ 繁體中文

Dictionary 用「名字」找資料，LINQ 用一句話對整個集合做篩選、排序、統計。這兩個工具在後端專案幾乎天天用。

### 重點摘要

- 建立 Dictionary，用鍵新增、修改、查詢值
- 用 `TryGetValue`、`ContainsKey` 安全地查詢
- LINQ 的 `Where`、`Select`、`OrderBy`、`Count`、`Average`、`Max`
- 箭頭函式（Lambda）`s => s >= 60` 的讀法
- 延遲執行：LINQ 查詢在走訪時才真正執行，`ToList()` 會立刻算好
- `GroupBy` 分組、`join` 依相同的鍵配對兩個集合

### 觀念講解

**Dictionary 的比喻：** 字典或電話簿。List 要用「第幾個」找資料，Dictionary 可以直接用「名字」找：查「蘋果」就拿到庫存 10。同一個鍵不能重複。

**LINQ 的比喻：** 對助理說「幫我把及格的分數挑出來，由高到低排好」。你只說要什麼，不用自己寫迴圈一筆筆檢查。

**Lambda `s => s >= 60`：** 念成「對每一個 s，問它是否大於等於 60」。箭頭左邊是「每一個元素叫什麼」，右邊是「要對它做什麼」。Lambda 背後的型別（`Func`、`Action`）和捕捉外面變數的陷阱見[第 25 章](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md)。

| LINQ 方法 | 做什麼 | 例子 |
| --- | --- | --- |
| `Where` | 篩選 | `scores.Where(s => s >= 60)` |
| `Select` | 每個元素換成另一個值 | `scores.Select(s => s + 10)` |
| `OrderBy` / `OrderByDescending` | 小到大 / 大到小排序 | `scores.OrderByDescending(s => s)` |
| `Count`、`Sum`、`Average`、`Max` | 統計 | `scores.Count(s => s < 60)` |
| `First` | 取第一個 | `sorted.First()` |

**延遲執行：** `scores.Where(...)` 回傳的不是算好的結果，而是一份「做法」，等到 `foreach`、`string.Join` 真正走訪時才去算，而且每走訪一次就重算一次。所以查詢寫好之後才加進清單的資料，走訪時也會被算進去。想把結果固定下來，就呼叫 `ToList()`（或 `ToArray()`）立刻執行，存成一份快照。`Count()`、`Average()`、`Max()` 這類回傳單一值的方法則會立刻執行。比喻：點餐時寫好的訂單，廚房要等你說「上菜」才開始做。

**分組與配對：**

- **`GroupBy`**：依某個值把元素分成好幾組，每組有 `Key`（分組依據）和組裡的元素，常接 `Count()`、`Sum()` 做小計。
- **`join`**：兩個集合各有一個可以對上的欄位（範例裡是顧客名字），就能把它們配對起來。這種多個集合的查詢用查詢語法（`from ... join ... on ... equals ... select ...`）比方法語法好讀。查詢語法的分組寫成 `group sale by sale.Category`。

範例用 `record Sale(...)` 一行宣告資料型別，record 的介紹見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)。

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

LINQ 部分的輸出：及格 100, 92, 85, 77；平均 75.7；最高 100，不及格 2 人。延遲執行那段印出「大於 1：2, 3, 4」和「快照：2, 3, 4」，分組印出「飲料：3 筆，共 125 元」「便當：2 筆，共 220 元」，配對印出四行，阿傑不在會員名單裡，所以沒有出現。可以先用第 6 章的 `foreach` 寫法自己算一次平均，再對照 `scores.Average()`，就能感受到 LINQ 省下多少程式碼。

### C# 版本小知識

這一章用到的東西，幾乎每個都對應到一個 C# 版本：

| 寫法 | 加入版本 |
| --- | --- |
| `Dictionary<TKey, TValue>`、`List<T>` 等泛型 | C# 2.0 |
| LINQ、Lambda `s => s >= 60`、擴充方法、匿名型別 | C# 3.0 |
| 索引初始設定式 `["蘋果"] = 10` | C# 6.0 |
| `TryGetValue("香蕉", out int bananas)`：在呼叫處宣告 `out` 變數 | C# 7.0 |
| `Dictionary<string, int> stock = new()`：目標型別 `new`；`record Sale(...)` | C# 9 |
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

`Where`、`Select` 這些方法本身就是「擴充方法」。C# 14 再加入擴充成員，除了方法，也能替現有型別加上屬性，例如 `empty.IsEmpty`。範例見 [第 17 章](../../03-whats-new/17-csharp-versions-1-to-6/README.zh-TW.md) 和 [第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **查不存在的鍵**：`stock["西瓜"]` 會丟出 `KeyNotFoundException`。不確定有沒有時，用 `TryGetValue` 或先 `ContainsKey`。
- **重複 `Add` 同一個鍵**：`stock.Add("蘋果", 1)` 在蘋果已存在時會出錯；用 `stock["蘋果"] = 1` 則是覆蓋。
- **忘了 LINQ 結果不是 List**：直接 `Console.WriteLine(passed)` 會印出一串型別名稱。用 `string.Join` 或 `.ToList()`。
- **多條執行緒共用同一個 Dictionary**：`Dictionary` 只在大家都只讀時安全。有多條執行緒要寫入時，見[第 33 章：Dictionary 與 ConcurrentDictionary](../../07-advanced-topics/33-dictionary-vs-concurrent-dictionary/README.zh-TW.md)。
- **補充：** 入門先掌握上表五種，再加上 `GroupBy` 就夠用了。執行時機、`Single`、`SelectMany` 與自己寫運算子見[第 21 章](../21-linq-in-depth/README.zh-TW.md)。
- **以為查詢寫好就算完了**：延遲執行的查詢每走訪一次就重算一次，來源改了結果也跟著變。需要固定的結果，或同一個查詢要用很多次時，先 `ToList()`。實際讀了幾次見[第 21 章](../21-linq-in-depth/README.zh-TW.md)。
- **以為 `join` 會保留所有資料**：`join` 只留下兩邊都對得上的資料（內部聯結），範例裡的阿傑沒有會員資料，就不會出現在結果裡。要保留就用 `LeftJoin`，見[第 21 章](../21-linq-in-depth/README.zh-TW.md)。
- **以為查資料庫的 LINQ 和查 `List` 的 LINQ 一樣**：查資料庫（例如 EF Core）時，Lambda 會變成表達式樹，再被翻譯成 SQL，不是每個方法都翻譯得了。見[第 29 章：表達式樹](../../07-advanced-topics/29-expression-trees/README.zh-TW.md)與[第 41 章](../../07-advanced-topics/41-ef-core/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：Dictionary&lt;TKey,TValue&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.generic.dictionary-2)
- [Microsoft Learn：語言整合查詢（LINQ）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/)
- [Microsoft Learn：標準查詢運算子概觀](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/)
- [Microsoft Learn：Lambda 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/lambda-expressions)
- [Microsoft Learn：LINQ 查詢簡介（含延遲執行）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/get-started/introduction-to-linq-queries)
- [Microsoft Learn：查詢運算式基本概念](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/get-started/query-expression-basics)
- [Microsoft Learn：分組資料](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/grouping-data)
- [Microsoft Learn：Join 操作](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/join-operations)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 04-linq/20-dictionary-and-linq
dotnet run
```

---

[← 上一章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../21-linq-in-depth/README.zh-TW.md)
