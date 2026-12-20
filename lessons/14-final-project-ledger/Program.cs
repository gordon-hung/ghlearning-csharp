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
