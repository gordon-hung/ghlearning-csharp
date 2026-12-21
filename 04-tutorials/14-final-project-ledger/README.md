# Chapter 14: Putting It Together: A Ledger App, and Where to Go Next

English ｜ [繁體中文](README.zh-TW.md)

This chapter ties the concepts from the previous 13 chapters together in a console "ledger" (expense tracker) that can save to a file and load it again the next time it starts.

### At a glance

- Breaking a requirement down into classes, methods and a main flow
- Combining classes, List, LINQ, exception handling and async file reading/writing
- Testing the program with many inputs, including invalid ones

### Requirements

1. The menu has: add an entry, list all, totals by category, save and exit.
2. Each entry has a date, a description, a category and an amount. The amount must be greater than 0.
3. A typo when entering the amount must not crash the program; ask the user to type it again.
4. On exit, save the data to `ledger.csv` and load it automatically on the next start; skip broken lines in the file and say so.

### Concepts used

| Concept | Used in |
| --- | --- |
| Loops, switch (Chapters 4–5) | main menu |
| Methods (Chapter 17) | `ReadDecimal` |
| Classes, encapsulation, constructors (Chapters 7–8) | `Entry`, `Ledger` |
| List, LINQ, GroupBy (Chapters 6, 15) | list all, totals by category |
| Exception handling, TryParse (Chapter 10) | amount validation, reading broken data |
| async/await (Chapter 16) | `SaveAsync`, `LoadAsync` |

### Suggested build order

1. **Step 1**: build only the `Entry` class plus "add an entry" and "list all", keeping data in memory.
2. **Step 2**: add totals by category using `GroupBy`: "put entries of the same category into one pile, then add up each pile".
3. **Step 3**: add saving and loading, and handle broken data.
4. **Testing**: write your own test list, e.g. typing abc, a negative number, an empty category, deleting the file and starting again, and try each one.

### Example code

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

### C# version notes

The ledger code spans several C# versions:

| Syntax in the code | Added in |
| --- | --- |
| `new { Category = g.Key, Total = ... }` anonymous types, `GroupBy` and other LINQ | C# 3.0 |
| `public int Count => _entries.Count;` expression body | C# 6.0 |
| `await ledger.LoadAsync(...)` | C# 5.0 (top-level `await` is C# 9) |
| `private readonly List<Entry> _entries = [];` collection expression | C# 12 |

`Entry` only holds data, so it could be declared as a C# 9 record, e.g. `record Entry(DateTime Date, string Note, string Category, decimal Amount);`. The "amount must be greater than 0" check would still have to be written separately, so the example keeps an ordinary class. Records are covered in [Chapter 12](../../03-whats-new/12-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Writing everything before running it**: write 100 lines before pressing run and you face a pile of errors. Run the program after every feature.
- **Can't find `ledger.csv`**: the file is saved in the folder the program runs from (with `dotnet run`, usually the project folder). Find it and open it to look inside.
- **`GroupBy` is hard to follow**: first write the category totals by hand with Chapter 15's Dictionary, then compare it with the `GroupBy` version.
- **A comma in the description**: CSV separates fields with commas, so a description containing a comma can't be read back after saving. This example deliberately keeps that limitation.

### Where to go next

- **Web API**: turn the ledger into a web service with ASP.NET Core; the `Entry` class can be reused as-is.
- **Database**: replace the CSV file with Entity Framework Core.
- **Desktop apps**: give the ledger a window with WinForms, WPF or .NET MAUI.
- **Unit tests**: write automated tests for `Entry` and `Ledger` with xUnit, turning "verify after you write it" into tests you can run again and again.

### Sources and further reading

- [Microsoft Learn: File.WriteAllLinesAsync method](https://learn.microsoft.com/dotnet/api/system.io.file.writealllinesasync)
- [Microsoft Learn: File.ReadAllLinesAsync method](https://learn.microsoft.com/dotnet/api/system.io.file.readalllinesasync)
- [Microsoft Learn: Grouping data (GroupBy)](https://learn.microsoft.com/dotnet/csharp/linq/standard-query-operators/grouping-data)
- [Microsoft Learn: Create a minimal API with ASP.NET Core](https://learn.microsoft.com/aspnet/core/tutorials/min-web-api)
- [Microsoft Learn: Overview of Entity Framework Core](https://learn.microsoft.com/ef/core/)
- [Microsoft Learn: What is Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/overview/)
- [Microsoft Learn: What is Windows Presentation Foundation (WPF)](https://learn.microsoft.com/dotnet/desktop/wpf/overview/)
- [Microsoft Learn: What is .NET MAUI?](https://learn.microsoft.com/dotnet/maui/what-is-maui)
- [Microsoft Learn: Unit testing C# with dotnet test and xUnit](https://learn.microsoft.com/dotnet/core/testing/unit-testing-csharp-with-xunit)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 04-tutorials/14-final-project-ledger
dotnet run
```

This example waits for input in the terminal; type what the prompt asks for and press Enter.

`ledger.csv` is saved in the folder you run `dotnet run` from (after the `cd` above, that is this folder).

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../../03-whats-new/13-csharp-versions-11-to-15/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../05-linq/15-dictionary-and-linq/README.md)
