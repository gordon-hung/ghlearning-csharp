# 第 14 章：綜合範例：記帳本與延伸方向

[English](README.md) ｜ 繁體中文

這一章用一個主控台「記帳本」把前面 13 章的觀念全部串起來，並能存檔、下次開啟再讀回來。

### 重點摘要

- 把一個需求拆成類別、方法和主流程
- 綜合使用類別、List、LINQ、例外處理、async 檔案讀寫
- 用多組輸入（包含錯誤輸入）測試程式

### 功能需求

1. 選單有：記一筆、列出全部、分類統計、存檔並離開。
2. 每筆紀錄有日期、說明、分類、金額。金額必須大於 0。
3. 輸入金額時打錯字不能讓程式當掉，要請使用者重打。
4. 離開時把資料存到 `ledger.csv`，下次啟動自動載入；檔案裡有壞掉的行就略過並提示。

### 用到的觀念

| 觀念 | 出現在 |
| --- | --- |
| 迴圈、switch（第 4–5 章） | 主選單 |
| 方法（第 17 章） | `ReadDecimal` |
| 類別、封裝、建構函式（第 7–8 章） | `Entry`、`Ledger` |
| List、LINQ、GroupBy（第 6、15 章） | 列出全部、分類統計 |
| 例外處理、TryParse（第 10 章） | 金額驗證、讀取壞資料 |
| async/await（第 16 章） | `SaveAsync`、`LoadAsync` |

### 建議實作步驟

1. **第一步**：先只做 `Entry` 類別與「記一筆、列出全部」，資料只放在記憶體。
2. **第二步**：加入分類統計，使用 `GroupBy`：「把同分類的紀錄放進同一堆，再對每一堆加總」。
3. **第三步**：加入存檔與讀檔，並處理壞資料。
4. **測試**：自己列出測試清單，例如輸入 abc、負數、空白分類、刪掉檔案再開，逐一試過。

### 範例程式

```csharp
// 期末專案：主控台記帳本
const string FilePath = "ledger.csv";
Ledger ledger = new Ledger();
await ledger.LoadAsync(FilePath);
Console.WriteLine($"已載入 {ledger.Count} 筆紀錄");

while (true)
{
    Console.WriteLine("\n1) 記一筆  2) 列出全部  3) 分類統計  0) 存檔並離開");
    string choice = Console.ReadLine() ?? "";

    if (choice == "0")
    {
        await ledger.SaveAsync(FilePath);
        Console.WriteLine("已存檔，再見！");
        break;
    }

    switch (choice)
    {
        case "1":
            Console.Write("說明：");
            string note = Console.ReadLine() ?? "";
            Console.Write("分類（例如 餐費、交通）：");
            string category = Console.ReadLine() ?? "其他";
            decimal amount = ReadDecimal("金額：");
            try
            {
                ledger.Add(new Entry(DateTime.Today, note, category, amount));
                Console.WriteLine("已記錄");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"沒有記錄：{ex.Message}");
            }
            break;
        case "2":
            ledger.PrintAll();
            break;
        case "3":
            ledger.PrintByCategory();
            break;
        default:
            Console.WriteLine("沒有這個選項");
            break;
    }
}

decimal ReadDecimal(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        if (decimal.TryParse(Console.ReadLine(), out decimal value))
            return value;
        Console.WriteLine("請輸入數字");
    }
}

// ---- 一筆紀錄 ----
class Entry
{
    public DateTime Date { get; }
    public string Note { get; }
    public string Category { get; }
    public decimal Amount { get; }

    public Entry(DateTime date, string note, string category, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("金額必須大於 0");
        Date = date;
        Note = note;
        Category = category;
        Amount = amount;
    }

    // 轉成一行文字存檔，例如 2026-12-18,午餐,餐費,120
    public string ToCsv() => $"{Date:yyyy-MM-dd},{Note},{Category},{Amount}";

    public static Entry FromCsv(string line)
    {
        string[] parts = line.Split(',');
        if (parts.Length != 4)
            throw new FormatException("欄位數量不對");
        return new Entry(DateTime.Parse(parts[0]), parts[1], parts[2], decimal.Parse(parts[3]));
    }
}

// ---- 帳本：管理所有紀錄 ----
class Ledger
{
    private readonly List<Entry> _entries = [];

    public int Count => _entries.Count;

    public void Add(Entry entry) => _entries.Add(entry);

    public void PrintAll()
    {
        if (_entries.Count == 0)
        {
            Console.WriteLine("還沒有任何紀錄");
            return;
        }
        foreach (Entry e in _entries.OrderBy(e => e.Date))
        {
            Console.WriteLine($"{e.Date:MM/dd} {e.Category,-4} {e.Note,-8} {e.Amount,8:N0} 元");
        }
        Console.WriteLine($"總計 {_entries.Sum(e => e.Amount):N0} 元");
    }

    public void PrintByCategory()
    {
        var groups = _entries
            .GroupBy(e => e.Category)
            .Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) })
            .OrderByDescending(x => x.Total);

        foreach (var g in groups)
        {
            Console.WriteLine($"{g.Category}：{g.Total:N0} 元");
        }
    }

    public async Task SaveAsync(string path)
    {
        var lines = _entries.Select(e => e.ToCsv());
        await File.WriteAllLinesAsync(path, lines);
    }

    public async Task LoadAsync(string path)
    {
        if (!File.Exists(path)) return;   // 第一次執行還沒有檔案
        string[] lines = await File.ReadAllLinesAsync(path);
        foreach (string line in lines)
        {
            try
            {
                _entries.Add(Entry.FromCsv(line));
            }
            catch (FormatException)
            {
                Console.WriteLine($"略過格式錯誤的一行：{line}");
            }
        }
    }
}
```

實測情境：記錄午餐 120、捷運 35（中途打錯成 abc 會要求重打）、晚餐 -5（被拒絕）、電影 320，分類統計顯示娛樂 320、餐費 120、交通 35，總計 475 元。重新啟動後載入 3 筆，檔案中格式錯誤的行會被略過並提示。

### C# 版本小知識

記帳本的程式碼橫跨了好幾個 C# 版本：

| 程式裡的寫法 | 加入版本 |
| --- | --- |
| `new { Category = g.Key, Total = ... }` 匿名型別、`GroupBy` 等 LINQ | C# 3.0 |
| `public int Count => _entries.Count;` 運算式主體 | C# 6.0 |
| `await ledger.LoadAsync(...)` | C# 5.0（頂層 `await` 是 C# 9） |
| `private readonly List<Entry> _entries = [];` 集合運算式 | C# 12 |

`Entry` 只放資料，也可以改用 C# 9 的 record 宣告，例如 `record Entry(DateTime Date, string Note, string Category, decimal Amount);`。不過金額必須大於 0 的檢查要另外寫，所以範例保留一般類別。record 見 [第 12 章](../../03-whats-new/12-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **一次寫完才執行**：寫了 100 行才按執行，就會面對一堆錯誤。每寫完一個功能就跑一次。
- **找不到 `ledger.csv`**：檔案會存在程式執行的資料夾（用 `dotnet run` 時通常是專案資料夾），找到它、打開看內容。
- **`GroupBy` 看不懂**：可以先用第 15 章的 Dictionary 自己寫一次分類加總，再對照 `GroupBy` 的寫法。
- **說明裡打了逗號**：CSV 用逗號分欄，說明裡有逗號時存檔後就讀不回來。這是這個範例刻意保留的限制。

### 延伸方向

- **Web API**：用 ASP.NET Core 把記帳本改成網路服務，`Entry` 類別可以直接沿用。
- **資料庫**：用 Entity Framework Core 取代 CSV 檔案。
- **桌面應用**：用 WinForms、WPF 或 .NET MAUI 幫記帳本加上視窗介面。
- **單元測試**：用 xUnit 幫 `Entry`、`Ledger` 寫自動化測試，讓「寫完要驗證」變成可以重複執行的測試。

### 資料來源與延伸閱讀

- [Microsoft Learn：File.WriteAllLinesAsync 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.io.file.writealllinesasync)
- [Microsoft Learn：File.ReadAllLinesAsync 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.io.file.readalllinesasync)
- [Microsoft Learn：資料分組（GroupBy）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/grouping-data)
- [Microsoft Learn：用 ASP.NET Core 建立 Minimal API](https://learn.microsoft.com/zh-tw/aspnet/core/tutorials/min-web-api)
- [Microsoft Learn：Entity Framework Core 概觀](https://learn.microsoft.com/zh-tw/ef/core/)
- [Microsoft Learn：什麼是 Windows Forms](https://learn.microsoft.com/zh-tw/dotnet/desktop/winforms/overview/)
- [Microsoft Learn：什麼是 Windows Presentation Foundation（WPF）](https://learn.microsoft.com/zh-tw/dotnet/desktop/wpf/overview/)
- [Microsoft Learn：什麼是 .NET MAUI？](https://learn.microsoft.com/zh-tw/dotnet/maui/what-is-maui)
- [Microsoft Learn：用 dotnet test 與 xUnit 對 C# 進行單元測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-csharp-with-xunit)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 04-tutorials/14-final-project-ledger
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

`ledger.csv` 會存在你執行 `dotnet run` 時所在的資料夾（照上面先 `cd` 進來就是這個資料夾）。

---

[← 上一章](../../03-whats-new/13-csharp-versions-11-to-15/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../05-linq/15-dictionary-and-linq/README.zh-TW.md)
