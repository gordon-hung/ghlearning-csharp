# 第 14 課：期末小專案與下一步

**Lesson 14: Final Project and Next Steps**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

期末專案是一個主控台「記帳本」，把 14 堂課學到的東西全部用上，並能存檔、下次開啟再讀回來。

### 本課目標

- 把一個需求拆成類別、方法和主流程
- 綜合使用類別、List、LINQ、例外處理、async 檔案讀寫
- 用多組輸入（包含錯誤輸入）測試自己的程式

### 需求說明（發給學生）

1. 選單有：記一筆、列出全部、分類統計、存檔並離開。
2. 每筆紀錄有日期、說明、分類、金額。金額必須大於 0。
3. 輸入金額時打錯字不能讓程式當掉，要請使用者重打。
4. 離開時把資料存到 `ledger.csv`，下次啟動自動載入；檔案裡有壞掉的行就略過並提示。

### 每課觀念用在哪裡

| 觀念 | 出現在 |
| --- | --- |
| 迴圈、switch（第 4–5 課） | 主選單 |
| 方法（第 6 課） | `ReadDecimal` |
| 類別、封裝、建構函式（第 8–9 課） | `Entry`、`Ledger` |
| List、LINQ、GroupBy（第 7、11 課） | 列出全部、分類統計 |
| 例外處理、TryParse（第 12 課） | 金額驗證、讀取壞資料 |
| async/await（第 13 課） | `SaveAsync`、`LoadAsync` |

### 建議進行方式

1. **第一階段（課堂 30 分鐘）**：先只做 `Entry` 類別與「記一筆、列出全部」，資料只放在記憶體。
2. **第二階段（課堂 30 分鐘）**：加入分類統計，介紹 `GroupBy`：「把同分類的紀錄放進同一堆，再對每一堆加總」。
3. **第三階段（課後）**：加入存檔與讀檔，並處理壞資料。
4. **驗收**：請學生自己列出測試清單，例如輸入 abc、負數、空白分類、刪掉檔案再開，逐一試過。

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

### 常見錯誤與教學提醒

- **一次寫完才執行**：新手常寫了 100 行才按執行，然後面對一堆錯誤。要求每寫完一個功能就跑一次。
- **找不到 `ledger.csv`**：檔案會存在程式執行的資料夾（用 `dotnet run` 時通常是專案資料夾）。帶學生一起找到它、打開看內容。
- **`GroupBy` 看不懂**：可以先用第 11 課的 Dictionary 自己寫一次分類加總，再秀 `GroupBy` 的寫法對照。
- 驗收時請學生互換程式，專門找對方程式的漏洞。這是讓新手理解「測試」價值最快的方法。

### 學完之後的下一步

- **Web API**：用 ASP.NET Core 把記帳本改成網路服務，`Entry` 類別可以直接沿用。
- **資料庫**：用 Entity Framework Core 取代 CSV 檔案。
- **桌面應用**：用 WinForms、WPF 或 .NET MAUI 幫記帳本加上視窗介面。
- **單元測試**：用 xUnit 幫 `Entry`、`Ledger` 寫自動化測試，讓「寫完要驗證」變成可以重複執行的測試。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/14-final-project-ledger
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

`ledger.csv` 會存在你執行 `dotnet run` 時所在的資料夾（照上面先 `cd` 進來就是本課資料夾）。

## English

The final project is a console "ledger" (expense tracker) that uses everything from the 14 lessons, and can save to a file and load it again the next time it starts.

### Lesson goals

- Break a requirement down into classes, methods and a main flow
- Combine classes, List, LINQ, exception handling and async file reading/writing
- Test your own program with many inputs, including invalid ones

### Requirements (hand out to students)

1. The menu has: add an entry, list all, totals by category, save and exit.
2. Each entry has a date, a description, a category and an amount. The amount must be greater than 0.
3. A typo when entering the amount must not crash the program; ask the user to type it again.
4. On exit, save the data to `ledger.csv` and load it automatically on the next start; skip broken lines in the file and say so.

### Where each lesson's concepts are used

| Concept | Used in |
| --- | --- |
| Loops, switch (Lessons 4–5) | main menu |
| Methods (Lesson 6) | `ReadDecimal` |
| Classes, encapsulation, constructors (Lessons 8–9) | `Entry`, `Ledger` |
| List, LINQ, GroupBy (Lessons 7, 11) | list all, totals by category |
| Exception handling, TryParse (Lesson 12) | amount validation, reading broken data |
| async/await (Lesson 13) | `SaveAsync`, `LoadAsync` |

### Suggested flow

1. **Stage 1 (30 minutes in class)**: build only the `Entry` class plus "add an entry" and "list all", keeping data in memory.
2. **Stage 2 (30 minutes in class)**: add totals by category and introduce `GroupBy`: "put entries of the same category into one pile, then add up each pile".
3. **Stage 3 (after class)**: add saving and loading, and handle broken data.
4. **Acceptance**: have students write their own test list, e.g. typing abc, a negative number, an empty category, deleting the file and starting again, and try each one.

### Sample code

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

Test scenario: record lunch 120, MRT 35 (typing abc by mistake asks you to retype), dinner -5 (rejected), movie 320. Totals by category show entertainment 320, meals 120, transport 35, 475 in total. After restarting, 3 entries are loaded, and malformed lines in the file are skipped with a message.

### Common mistakes and teaching tips

- **Writing everything before running it**: beginners often write 100 lines before pressing run, then face a pile of errors. Require them to run the program after every feature.
- **Can't find `ledger.csv`**: the file is saved in the folder the program runs from (with `dotnet run`, usually the project folder). Find it together with the students and open it to look inside.
- **`GroupBy` is hard to follow**: first write the category totals by hand with Lesson 11's Dictionary, then show the `GroupBy` version side by side.
- At acceptance time, have students swap programs and hunt for holes in each other's code. It's the fastest way for beginners to understand the value of "testing".

### Where to go next

- **Web API**: turn the ledger into a web service with ASP.NET Core; the `Entry` class can be reused as-is.
- **Database**: replace the CSV file with Entity Framework Core.
- **Desktop apps**: give the ledger a window with WinForms, WPF or .NET MAUI.
- **Unit tests**: write automated tests for `Entry` and `Ledger` with xUnit, turning "verify after you write it" into tests you can run again and again.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/14-final-project-ledger
dotnet run
```

This sample waits for input in the terminal; type what the prompt asks for and press Enter.

`ledger.csv` is saved in the folder you run `dotnet run` from (after the `cd` above, that is this lesson's folder).

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 13 課 / Lesson 13](../13-async-await/README.md) ｜ [課程目錄 / Contents](../../README.md)
