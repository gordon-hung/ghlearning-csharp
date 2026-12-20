# 第 11 課：Dictionary 與 LINQ 入門

**Lesson 11: Introduction to Dictionary and LINQ**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

Dictionary 用「名字」找資料，LINQ 用一句話對整個集合做篩選、排序、統計。這兩個工具在後端專案幾乎天天用。

### 本課目標

- 建立 Dictionary，用鍵新增、修改、查詢值
- 用 `TryGetValue`、`ContainsKey` 安全地查詢
- 用 LINQ 的 `Where`、`Select`、`OrderBy`、`Count`、`Average`、`Max` 處理集合
- 看懂 `s => s >= 60` 這種箭頭函式（Lambda）

### 講解重點

**Dictionary 的比喻：** 字典或電話簿。List 要用「第幾個」找資料，Dictionary 可以直接用「名字」找：查「蘋果」就拿到庫存 10。同一個鍵不能重複。

**LINQ 的比喻：** 對助理說「幫我把及格的考卷挑出來，由高到低排好」。你只說要什麼，不用自己寫迴圈一張張檢查。

**Lambda `s => s >= 60`：** 念成「對每一個 s，問它是否大於等於 60」。箭頭左邊是「每一個元素叫什麼」，右邊是「要對它做什麼」。

| LINQ 方法 | 做什麼 | 例子 |
| --- | --- | --- |
| `Where` | 篩選 | `scores.Where(s => s >= 60)` |
| `Select` | 每個元素換成另一個值 | `scores.Select(s => s + 10)` |
| `OrderBy` / `OrderByDescending` | 小到大 / 大到小排序 | `scores.OrderByDescending(s => s)` |
| `Count`、`Sum`、`Average`、`Max` | 統計 | `scores.Count(s => s < 60)` |
| `First` | 取第一個 | `sorted.First()` |

### 示範程式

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

LINQ 部分的輸出：及格 100, 92, 85, 77；平均 75.7；最高 100，不及格 2 人。建議先用第 7 課的 `foreach` 寫法算一次平均，再秀出 `scores.Average()`，學生會很有感。

### 常見錯誤與教學提醒

- **查不存在的鍵**：`stock["西瓜"]` 會丟出 `KeyNotFoundException`。不確定有沒有時，用 `TryGetValue` 或先 `ContainsKey`。
- **重複 `Add` 同一個鍵**：`stock.Add("蘋果", 1)` 在蘋果已存在時會出錯；用 `stock["蘋果"] = 1` 則是覆蓋。
- **忘了 LINQ 結果不是 List**：直接 `Console.WriteLine(passed)` 會印出一串型別名稱。用 `string.Join` 或 `.ToList()`。
- LINQ 一開始只教上表五種就夠。`GroupBy` 留到期末專案再介紹。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/11-dictionary-and-linq
dotnet run
```

## English

A Dictionary finds data by "name", and LINQ filters, sorts and summarizes a whole collection in one sentence. Back-end projects use both almost every day.

### Lesson goals

- Create a Dictionary and add, change and look up values by key
- Look up safely with `TryGetValue` and `ContainsKey`
- Process collections with the LINQ methods `Where`, `Select`, `OrderBy`, `Count`, `Average` and `Max`
- Read arrow functions (lambdas) such as `s => s >= 60`

### Key ideas

**Dictionary analogy:** a dictionary or a phone book. A List finds data by "which position"; a Dictionary finds it directly by "name": look up "蘋果" (apple) and you get a stock of 10. The same key can't appear twice.

**LINQ analogy:** telling an assistant "pick out the passing exam papers and sort them from highest to lowest". You only say what you want; you don't write a loop to check each paper yourself.

**Lambda `s => s >= 60`:** read it as "for each s, ask whether it is at least 60". The left of the arrow is "what each element is called"; the right is "what to do with it".

| LINQ method | What it does | Example |
| --- | --- | --- |
| `Where` | filter | `scores.Where(s => s >= 60)` |
| `Select` | turn each element into another value | `scores.Select(s => s + 10)` |
| `OrderBy` / `OrderByDescending` | sort ascending / descending | `scores.OrderByDescending(s => s)` |
| `Count`, `Sum`, `Average`, `Max` | statistics | `scores.Count(s => s < 60)` |
| `First` | take the first element | `sorted.First()` |

### Demo code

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

Output of the LINQ part: passing scores 100, 92, 85, 77; average 75.7; highest 100, 2 students failed. Calculate the average once with the `foreach` approach from Lesson 7 first, then show `scores.Average()`; students will really feel the difference.

### Common mistakes and teaching tips

- **Looking up a missing key**: `stock["西瓜"]` throws `KeyNotFoundException`. When unsure whether a key exists, use `TryGetValue` or check `ContainsKey` first.
- **Calling `Add` twice with the same key**: `stock.Add("蘋果", 1)` fails when the key already exists; `stock["蘋果"] = 1` overwrites instead.
- **Forgetting that a LINQ result is not a List**: `Console.WriteLine(passed)` prints a type name. Use `string.Join` or `.ToList()`.
- At first, the five kinds in the table above are enough LINQ. Save `GroupBy` for the final project.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/11-dictionary-and-linq
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 10 課 / Lesson 10](../10-inheritance-and-interfaces/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 12 課 / Lesson 12 →](../12-exception-handling/README.md)
